using UnityEngine;
using UnityEngine.Events;
using UI;
using Unity.VisualScripting;

#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using System.Diagnostics;
using System;
#endif

public class IFrameController : MonoBehaviour
{
    [Header("Iframe Configuration")]
    [SerializeField] private string iframeName = "webview";
    [SerializeField] private string defaultURL = "https://www.google.com";
    [SerializeField] private bool loadOnStart = true;
    [SerializeField] private bool showOnStart = false;
    [SerializeField] private bool destroyOnHide = true; // New setting for destroy/recreate approach
    
    [Header("PopUp Window Integration")]
    [SerializeField] private PopUpWindow linkedPopUpWindow;
    [SerializeField] private bool syncWithPopUpVisibility = true;
    [SerializeField] private bool hideOnPopUpClose = true;
    
    [Header("Position and Size Constraints")]
    [SerializeField] private bool useRelativePositioning = true;
    [SerializeField] private Vector2 relativePosition = new Vector2(0.1f, 0.1f); // 0-1 range
    [SerializeField] private Vector2 relativeSize = new Vector2(0.8f, 0.8f); // 0-1 range
    [SerializeField] private Vector2 absoluteMargins = Vector2.zero; // Fallback for absolute positioning
    [SerializeField] private Rect maxScreenRect = new Rect(0.05f, 0.05f, 0.9f, 0.9f); // Max 90% of screen
    [SerializeField] private Rect minScreenRect = new Rect(0.1f, 0.1f, 0.3f, 0.3f); // Min 30% of screen
    
    [Header("Events")]
    public UnityEvent onPageLoaded;
    public UnityEvent onPageError;
    
    private bool isInitialized = false;
    private bool isVisible = false;
    private RectTransform popUpRectTransform;
    private Canvas parentCanvas;
    
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
    private Process browserProcess;
#endif
    
    private bool lastPopUpVisibility = false;
    
    private void Update()
    {
        if (syncWithPopUpVisibility && linkedPopUpWindow != null)
        {
            bool currentPopUpVisibility = linkedPopUpWindow.IsWindowVisible();
            
            // Debug logging
            if (currentPopUpVisibility != lastPopUpVisibility)
            {
                
                if (currentPopUpVisibility)
                {
                    OnPopUpWindowShown();
                }
                else
                {
                    OnPopUpWindowHidden();
                }
                
                lastPopUpVisibility = currentPopUpVisibility;
            }
        }
    }
    
    private void Start()
    {        
        SetupPopUpIntegration();
        
        if (loadOnStart)
            InitializeIframe(defaultURL);
    }
    
    private void SetupPopUpIntegration()
    {        
        if (linkedPopUpWindow != null)
        {            
            // Get RectTransform and Canvas for positioning calculations
            popUpRectTransform = linkedPopUpWindow.GetComponent<RectTransform>();
            parentCanvas = linkedPopUpWindow.GetComponentInParent<Canvas>();
            
            // Test initial visibility
            bool initialVisibility = linkedPopUpWindow.IsWindowVisible();
            lastPopUpVisibility = initialVisibility;
        }
    }
    
    public void InitializeIframe(string url)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (!isInitialized)
        {
            // Initialize the iframe using the unity-webview system
            Application.ExternalEval($"unityWebView.init('{iframeName}');");
            isInitialized = true;
            
            // Set up event handlers
            Application.ExternalCall("unityWebView.onLoadComplete", iframeName, "OnPageLoaded");
            Application.ExternalCall("unityWebView.onError", iframeName, "OnPageError");
        }
        
        // Load the URL
        SetIframeURL(url);
        
        // Set initial visibility
        SetIframeVisibility(showOnStart);
        
        // Set initial position and size
        UpdateIframePosition();
#elif UNITY_STANDALONE_WIN || UNITY_EDITOR
        if (!isInitialized)
        {
            try
            {
                // Launch browser window for Windows build
                browserProcess = new Process();
                browserProcess.StartInfo.FileName = "cmd.exe";
                browserProcess.StartInfo.Arguments = $"/c start {url}";
                browserProcess.StartInfo.CreateNoWindow = true;
                browserProcess.StartInfo.UseShellExecute = false;
                browserProcess.Start();
                isInitialized = true;
                isVisible = true;
                
                onPageLoaded?.Invoke();
            }
            catch (Exception e)
            {
                
            }
        }
#else
        Debug.Log($"IFrame would load URL: {url} (WebGL/Windows only)");
#endif
    }
    
    public void SetIframeURL(string url)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (isInitialized)
        {
            Application.ExternalEval($"unityWebView.loadURL('{iframeName}', '{url}');");
        }
        else
        {
            Debug.LogWarning("Iframe not initialized. Call InitializeIframe() first.");
        }
#else
        
#endif
    }

    public void SetIframeVisibility(bool visible)
    {
        isVisible = visible;
#if UNITY_WEBGL && !UNITY_EDITOR
        if (isInitialized)
        {
            Application.ExternalEval($"unityWebView.setVisibility('{iframeName}', '{visible.ToString().ToLower()}')");
            if (!visible) DestroyIframe();  // Жестко убиваем каждый раз
        }
#endif
    }

    /*public void SetIframeVisibility(bool visible)
    {
        isVisible = visible;
#if UNITY_WEBGL && !UNITY_EDITOR
        if (isInitialized)
        {
            // Primary method: use unity-webview visibility
            Application.ExternalEval($"unityWebView.setVisibility('{iframeName}', {visible.ToString().ToLower()});");
            
            // Fallback method: directly manipulate iframe style
            if (visible)
            {
                Application.ExternalEval($"document.getElementById('webview_{iframeName}').style.display = 'block';");
                Application.ExternalEval($"document.getElementById('webview_{iframeName}').style.visibility = 'visible';");
                Application.ExternalEval($"document.getElementById('webview_{iframeName}').style.pointerEvents = 'auto';");
            }
            else
            {
                Application.ExternalEval($"document.getElementById('webview_{iframeName}').style.display = 'none';");
                Application.ExternalEval($"document.getElementById('webview_{iframeName}').style.visibility = 'hidden';");
                Application.ExternalEval($"document.getElementById('webview_{iframeName}').style.pointerEvents = 'none';");
            }
            
            // Additional fallback: move iframe completely off-screen when hidden
            if (!visible)
            {
                Application.ExternalEval($"document.getElementById('webview_{iframeName}').style.left = '-9999px';");
                Application.ExternalEval($"document.getElementById('webview_{iframeName}').style.top = '-9999px';");
            }
            else
            {
                // Restore normal positioning when shown
                UpdateIframePosition();
            }
        }
#else
        
#endif
    }*/
    
    public void SetIframeMargins(int left, int top, int right, int bottom)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (isInitialized)
        {
            Application.ExternalEval($"unityWebView.setMargins('{iframeName}', {left}, {top}, {right}, {bottom});");
        }
#else
        
#endif
    }
    
    public void SetIframeRect(Rect rect)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (isInitialized)
        {
            // Convert rect to margins
            int left = (int)(rect.x * Screen.width / 100);
            int top = (int)(rect.y * Screen.height / 100);
            int right = (int)((100 - rect.x - rect.width) * Screen.width / 100);
            int bottom = (int)((100 - rect.y - rect.height) * Screen.height / 100);
            
            SetIframeMargins(left, top, right, bottom);
        }
#else
        
#endif
    }
    
    public void ExecuteJavaScript(string jsCode)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (isInitialized)
        {
            Application.ExternalEval($"unityWebView.evaluateJS('{iframeName}', '{jsCode}');");
        }
#else
        
#endif
    }
    
    public void ShowIframe()
    {
        SetIframeVisibility(true);
    }
    
    public void HideIframe()
    {
        SetIframeVisibility(false);
    }
    
    public void ToggleIframe()
    {
        SetIframeVisibility(!isVisible);
    }
    
    public void ReloadPage()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (isInitialized)
        {
            ExecuteJavaScript("window.location.reload();");
        }
#else
        
#endif
    }
    
    public void DestroyIframe()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (isInitialized)
        {
            Debug.Log($"Destroying iframe: {iframeName}");
            
            // Try multiple destruction methods
            Application.ExternalEval($"unityWebView.destroy('{iframeName}');");
            
            // Direct DOM removal as fallback
            Application.ExternalEval($"var iframe = document.getElementById('webview_{iframeName}'); if (iframe) {{ iframe.remove(); }}");
            
            // Also try removing by class or other selectors
            Application.ExternalEval($"var iframes = document.querySelectorAll('iframe'); iframes.forEach(function(i) {{ if (i.id && i.id.includes('{iframeName}')) {{ i.remove(); }} }});");
            
            isInitialized = false;
            Debug.Log($"Iframe {iframeName} destruction complete");
        }
        else
        {
            Debug.Log($"Iframe {iframeName} not initialized, nothing to destroy");
        }
#elif UNITY_STANDALONE_WIN || UNITY_EDITOR
        if (isInitialized && browserProcess != null)
        {
            try
            {
                // Close browser window for Windows build
                browserProcess.Kill();
                browserProcess.Dispose();
                browserProcess = null;
                isInitialized = false;
                isVisible = false;
                
                
            }
            catch (Exception e)
            {
                
            }
        }
#else
        Debug.Log("Iframe would be destroyed (WebGL/Windows only)");
#endif
    }
    
    // Manual test methods for debugging
    [ContextMenu("Test Destroy IFrame")]
    public void TestDestroyIframe()
    {
        
        DestroyIframe();
    }
    
    [ContextMenu("Test Create IFrame")]
    public void TestCreateIframe()
    {
        
        InitializeIframe(defaultURL);
    }
    
    [ContextMenu("Test Show IFrame")]
    public void TestShowIframe()
    {
        
        if (!isInitialized)
        {
            
            InitializeIframe(defaultURL);
        }
        ShowIframe();
    }
    
    [ContextMenu("Test Hide IFrame")]
    public void TestHideIframe()
    {
        
        if (isInitialized)
        {
            HideIframe();
        }
        else
        {
            
        }
    }
    
    [ContextMenu("Check PopUp Status")]
    public void CheckPopUpStatus()
    {
        if (linkedPopUpWindow != null)
        {
            bool isVisible = linkedPopUpWindow.IsWindowVisible();
        }
        else
        {
        }
    }
    
    // These methods are called from JavaScript
    public void OnPageLoaded(string url)
    {
        onPageLoaded?.Invoke();
    }
    
    public void OnPageError(string error)
    {
        onPageError?.Invoke();
    }
    
    // PopUp Window Event Handlers
    private void OnPopUpWindowShown()
    {
        if (syncWithPopUpVisibility)
        {
            if (destroyOnHide)
            {
                // Recreate iframe when popup is shown
                InitializeIframe(defaultURL);
            }
            else
            {
                // Just show the existing iframe
                ShowIframe();
                UpdateIframePosition();
            }
        }
    }
    
    private void OnPopUpWindowHidden()
    {
        if (syncWithPopUpVisibility)
        {
            if (destroyOnHide)
            {
                // Completely destroy iframe when popup is hidden
                DestroyIframe();
            }
            else
            {
                // Just hide the existing iframe
                HideIframe();
            }
        }
    }
    
    private void OnPopUpWindowClosed()
    {
        if (hideOnPopUpClose)
        {
            if (destroyOnHide)
            {
                // Completely destroy iframe when popup is closed
                DestroyIframe();
            }
            else
            {
                // Just hide the existing iframe
                HideIframe();
            }
        }
    }
    
    // Position and Size Management
    private void UpdateIframePosition()
    {
        if (useRelativePositioning && popUpRectTransform != null)
        {
            SetIframeToPopUpBounds();
        }
        else
        {
            SetIframeToRelativeBounds();
        }
    }
    
    private void SetIframeToPopUpBounds()
    {
        if (popUpRectTransform == null || parentCanvas == null)
        {
            SetIframeToRelativeBounds();
            return;
        }
        
        // Get the world corners of the PopUp window
        Vector3[] corners = new Vector3[4];
        popUpRectTransform.GetWorldCorners(corners);
        
        // Convert to screen coordinates
        Camera uiCamera = parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : parentCanvas.worldCamera;
        
        for (int i = 0; i < corners.Length; i++)
        {
            if (uiCamera != null)
            {
                corners[i] = uiCamera.WorldToScreenPoint(corners[i]);
            }
        }
        
        // Calculate bounds with constraints
        float minX = corners[0].x;
        float minY = corners[0].y;
        float maxX = corners[2].x;
        float maxY = corners[2].y;
        
        // Apply size constraints
        float width = Mathf.Clamp(maxX - minX, 
            Screen.width * minScreenRect.width, 
            Screen.width * maxScreenRect.width);
        float height = Mathf.Clamp(maxY - minY, 
            Screen.height * minScreenRect.height, 
            Screen.height * maxScreenRect.height);
        
        // Center the iframe within the bounds
        float centerX = (minX + maxX) / 2;
        float centerY = (minY + maxY) / 2;
        
        // Calculate final position and size
        float finalX = Mathf.Clamp(centerX - width / 2, 0, Screen.width - width);
        float finalY = Mathf.Clamp(centerY - height / 2, 0, Screen.height - height);
        
        // Convert to margins for the WebGL template
        int left = (int)finalX;
        int top = (int)(Screen.height - finalY - height);
        int right = (int)(Screen.width - finalX - width);
        int bottom = (int)finalY;
        
        SetIframeMargins(left, top, right, bottom);
    }
    
    private void SetIframeToRelativeBounds()
    {
        // Calculate constrained position and size
        float constrainedX = Mathf.Clamp(relativePosition.x, minScreenRect.x, maxScreenRect.x);
        float constrainedY = Mathf.Clamp(relativePosition.y, minScreenRect.y, maxScreenRect.y);
        float constrainedWidth = Mathf.Clamp(relativeSize.x, minScreenRect.width, maxScreenRect.width);
        float constrainedHeight = Mathf.Clamp(relativeSize.y, minScreenRect.height, maxScreenRect.height);
        
        // Convert to pixel margins
        int left = (int)(constrainedX * Screen.width);
        int top = (int)((1 - constrainedY - constrainedHeight) * Screen.height);
        int right = (int)((1 - constrainedX - constrainedWidth) * Screen.width);
        int bottom = (int)(constrainedY * Screen.height);
        
        SetIframeMargins(left, top, right, bottom);
    }
    
    // Public methods for size control
    public void SetRelativeSize(Vector2 size)
    {
        relativeSize = size;
        UpdateIframePosition();
    }
    
    public void SetRelativePosition(Vector2 position)
    {
        relativePosition = position;
        UpdateIframePosition();
    }
    
    public void SetMaxScreenRect(Rect maxRect)
    {
        maxScreenRect = maxRect;
        UpdateIframePosition();
    }
    
    public void SetMinScreenRect(Rect minRect)
    {
        minScreenRect = minRect;
        UpdateIframePosition();
    }
    
    public void LinkToPopUpWindow(PopUpWindow popUpWindow)
    {
        linkedPopUpWindow = popUpWindow;
        SetupPopUpIntegration();
        UpdateIframePosition();
    }
    
    private void OnDestroy()
    {
        // Destroy iframe if it's initialized
        if (isInitialized)
        {
            DestroyIframe();
        }
        
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
        // Clean up browser process for Windows builds
        if (browserProcess != null)
        {
            try
            {
                if (!browserProcess.HasExited)
                {
                    browserProcess.Kill();
                }
                browserProcess.Dispose();
            }
            catch (Exception e)
            {
            }
        }
#endif
    }
    
    // Getters
    public bool IsInitialized => isInitialized;
    public bool IsVisible => isVisible;
    public string IframeName => iframeName;
}