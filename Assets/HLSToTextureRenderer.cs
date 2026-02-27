using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System;
using System.IO;
using System.Threading.Tasks;

[ExecuteInEditMode]
public class HLSToTextureRenderer : MonoBehaviour
{
    [Header("Stream Configuration")]
    [SerializeField] private string streamUrl = "https://videos-3.earthcam.com/fecnetwork/22640.flv/chunklist_w1820937089.m3u8";
    [SerializeField] private RenderTexture targetRenderTexture;
    [SerializeField] private Material targetMaterial;
    [SerializeField] private bool autoPlay = true;
    [SerializeField] private bool debugMode = true;
    
    [Header("Performance Settings")]
    [SerializeField] private int maxConcurrentDownloads = 3;
    [SerializeField] private float bufferSize = 5f; // seconds of buffer
    [SerializeField] private int retryAttempts = 3;
    [SerializeField] private float retryDelay = 2f;
    
    // Internal state
    private Dictionary<string, byte[]> segmentCache = new Dictionary<string, byte[]>();
    private Queue<string> segmentQueue = new Queue<string>();
    private Queue<string> playbackQueue = new Queue<string>();
    private string currentSegmentUrl;
    private bool isPlaying = false;
    private bool isLoading = false;
    private float currentPlaybackTime = 0f;
    private float segmentDuration = 0f;
    private string playlistBaseUrl;
    private float lastPlaylistUpdate = 0f;
    private float playlistUpdateInterval = 10f;
    private int currentRetryCount = 0;
    
    // Video decoding (simplified - in production you'd use a proper video decoder)
    private Texture2D videoTexture;
    private int videoWidth = 1920;
    private int videoHeight = 1080;
    
    // Events
    public event Action OnStreamStarted;
    public event Action OnStreamStopped;
    public event Action<string> OnError;
    
    void Start()
    {
        if (targetRenderTexture == null)
        {
            targetRenderTexture = new RenderTexture(videoWidth, videoHeight, 24, RenderTextureFormat.Default);
            targetRenderTexture.Create();
        }
        
        videoTexture = new Texture2D(videoWidth, videoHeight, TextureFormat.RGB24, false);
        
        if (autoPlay)
        {
            StartStream();
        }
    }
    
    void Update()
    {
        if (isPlaying && !isLoading)
        {
            currentPlaybackTime += Time.deltaTime;
            
            // Check if we need to play next segment
            if (currentPlaybackTime >= segmentDuration && playbackQueue.Count > 0)
            {
                PlayNextSegment();
            }
            
            // Update playlist periodically for live streams
            if (Time.time - lastPlaylistUpdate > playlistUpdateInterval)
            {
                _ = UpdatePlaylistAsync();
                lastPlaylistUpdate = Time.time;
            }
            
            // Render current frame to RenderTexture
            RenderToTexture();
        }
    }
    
    public async void StartStream()
    {
        if (isLoading) return;
        
        isLoading = true;
        currentRetryCount = 0;
        
        try
        {
            await LoadPlaylistAsync();
            isPlaying = true;
            OnStreamStarted?.Invoke();
            
            if (debugMode)
                Debug.Log("HLS Stream started successfully");
        }
        catch (Exception e)
        {
            OnError?.Invoke($"Failed to start stream: {e.Message}");
            if (debugMode)
                Debug.LogError($"Stream start error: {e.Message}");
        }
        finally
        {
            isLoading = false;
        }
    }
    
    public void StopStream()
    {
        isPlaying = false;
        segmentQueue.Clear();
        playbackQueue.Clear();
        segmentCache.Clear();
        currentPlaybackTime = 0f;
        OnStreamStopped?.Invoke();
        
        if (debugMode)
            Debug.Log("HLS Stream stopped");
    }
    
    private async Task LoadPlaylistAsync()
    {
        using (UnityWebRequest request = UnityWebRequest.Get(streamUrl))
        {
            request.timeout = 10;
            await request.SendWebRequest();
            
            if (request.result == UnityWebRequest.Result.Success)
            {
                ParsePlaylist(request.downloadHandler.text);
                playlistBaseUrl = GetBaseUrl(streamUrl);
                await PreloadSegments();
            }
            else
            {
                throw new Exception($"Failed to load playlist: {request.error}");
            }
        }
    }
    
    private async Task UpdatePlaylistAsync()
    {
        try
        {
            await LoadPlaylistAsync();
        }
        catch (Exception e)
        {
            if (debugMode)
                Debug.LogWarning($"Playlist update failed: {e.Message}");
        }
    }
    
    private void ParsePlaylist(string playlistContent)
    {
        // Clear existing segments but keep cache
        segmentQueue.Clear();
        
        string[] lines = playlistContent.Split('\n');
        foreach (string line in lines)
        {
            string trimmedLine = line.Trim();
            
            if (trimmedLine.StartsWith("#EXTINF:"))
            {
                // Extract duration
                Match durationMatch = Regex.Match(line, @"#EXTINF:([\d.]+)");
                if (durationMatch.Success)
                {
                    float duration = float.Parse(durationMatch.Groups[1].Value);
                    segmentDuration = duration;
                }
            }
            else if (!trimmedLine.StartsWith("#") && !string.IsNullOrEmpty(trimmedLine))
            {
                // This is a segment URL
                segmentQueue.Enqueue(trimmedLine);
            }
        }
        
        if (debugMode)
            Debug.Log($"Parsed {segmentQueue.Count} segments from playlist");
    }
    
    private async Task PreloadSegments()
    {
        List<Task> downloadTasks = new List<Task>();
        int downloadedCount = 0;
        
        while (segmentQueue.Count > 0 && downloadedCount < maxConcurrentDownloads)
        {
            string segment = segmentQueue.Dequeue();
            string fullUrl = playlistBaseUrl + segment;
            
            if (!segmentCache.ContainsKey(segment))
            {
                downloadTasks.Add(DownloadSegmentAsync(segment, fullUrl));
                downloadedCount++;
            }
            else
            {
                playbackQueue.Enqueue(segment);
            }
        }
        
        if (downloadTasks.Count > 0)
        {
            await Task.WhenAll(downloadTasks);
        }
    }
    
    private async Task DownloadSegmentAsync(string segmentName, string segmentUrl)
    {
        try
        {
            using (UnityWebRequest request = UnityWebRequest.Get(segmentUrl))
            {
                request.timeout = 15;
                await request.SendWebRequest();
                
                if (request.result == UnityWebRequest.Result.Success)
                {
                    segmentCache[segmentName] = request.downloadHandler.data;
                    playbackQueue.Enqueue(segmentName);
                    
                    // Continue downloading if there are more segments
                    if (segmentQueue.Count > 0 && playbackQueue.Count < bufferSize)
                    {
                        string nextSegment = segmentQueue.Dequeue();
                        string nextUrl = playlistBaseUrl + nextSegment;
                        _ = DownloadSegmentAsync(nextSegment, nextUrl);
                    }
                }
                else
                {
                    throw new Exception($"Download failed: {request.error}");
                }
            }
        }
        catch (Exception e)
        {
            OnError?.Invoke($"Segment download error: {e.Message}");
            if (debugMode)
                Debug.LogError($"Segment download error: {e.Message}");
        }
    }
    
    private void PlayNextSegment()
    {
        if (playbackQueue.Count == 0) return;
        
        string segmentName = playbackQueue.Dequeue();
        if (segmentCache.TryGetValue(segmentName, out byte[] segmentData))
        {
            // Process segment data (simplified - you'd need proper video decoding here)
            ProcessSegmentData(segmentData);
            currentPlaybackTime = 0f;
            
            // Remove old segments from cache to manage memory
            if (segmentCache.Count > 10)
            {
                string oldestKey = segmentCache.Keys.GetEnumerator().Current;
                segmentCache.Remove(oldestKey);
            }
        }
    }
    
    private void ProcessSegmentData(byte[] segmentData)
    {
        // This is a simplified version - in production you'd use a proper video decoder
        // For now, we'll create a dummy texture pattern to simulate video frames
        
        // Create a simple animated pattern as placeholder
        Color32[] pixels = new Color32[videoWidth * videoHeight];
        float time = Time.time;
        
        for (int y = 0; y < videoHeight; y++)
        {
            for (int x = 0; x < videoWidth; x++)
            {
                int index = y * videoWidth + x;
                
                // Create a moving pattern to simulate video
                float r = Mathf.Sin(time + x * 0.01f) * 0.5f + 0.5f;
                float g = Mathf.Sin(time + y * 0.01f + 2f) * 0.5f + 0.5f;
                float b = Mathf.Sin(time + (x + y) * 0.005f + 4f) * 0.5f + 0.5f;
                
                pixels[index] = new Color32(
                    (byte)(r * 255),
                    (byte)(g * 255),
                    (byte)(b * 255),
                    255
                );
            }
        }
        
        videoTexture.SetPixels32(pixels);
        videoTexture.Apply();
    }
    
    private void RenderToTexture()
    {
        if (targetRenderTexture != null && videoTexture != null)
        {
            RenderTexture.active = targetRenderTexture;
            Graphics.Blit(videoTexture, targetRenderTexture);
            RenderTexture.active = null;
            
            // If target material is assigned, update its main texture
            if (targetMaterial != null)
            {
                targetMaterial.mainTexture = targetRenderTexture;
            }
        }
    }
    
    private string GetBaseUrl(string url)
    {
        Uri uri = new Uri(url);
        return uri.AbsoluteUri.Substring(0, uri.AbsoluteUri.LastIndexOf('/') + 1);
    }
    
    void OnDestroy()
    {
        StopStream();
        
        if (videoTexture != null)
        {
            DestroyImmediate(videoTexture);
        }
        
        if (targetRenderTexture != null)
        {
            targetRenderTexture.Release();
        }
    }
    
    // Public utility methods
    public void SetStreamUrl(string url)
    {
        if (isPlaying)
        {
            StopStream();
        }
        streamUrl = url;
    }
    
    public void SetTargetRenderTexture(RenderTexture renderTexture)
    {
        targetRenderTexture = renderTexture;
    }
    
    public bool IsPlaying => isPlaying;
    public bool IsLoading => isLoading;
    public float PlaybackTime => currentPlaybackTime;
    public int BufferedSegments => playbackQueue.Count;
    
    // Editor helper
    [ContextMenu("Test Stream")]
    void TestStream()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("Test Stream can only be run in play mode");
            return;
        }
        
        StartStream();
    }
    
    [ContextMenu("Stop Test Stream")]
    void StopTestStream()
    {
        StopStream();
    }
}
