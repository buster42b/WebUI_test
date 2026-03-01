using UnityEngine;
using System.Collections.Generic;
using System;

namespace UI
{
    public class WebGLIframeManager : MonoBehaviour
    {
        [Header("Iframe Management")]
        [SerializeField] private List<IFrameController> registeredIframes = new List<IFrameController>();
        [SerializeField] private IFrameController activeIframe;
        
        [Header("Global Settings")]
        [SerializeField] private bool hideAllOnStart = true;
        [SerializeField] private bool allowMultipleVisible = false;
        
        public static WebGLIframeManager Instance { get; private set; }
        
        public event Action<IFrameController> OnActiveIframeChanged;
        public event Action<IFrameController> OnIframeRegistered;
        public event Action<IFrameController> OnIframeUnregistered;
        
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
                return;
            }
        }
        
        private void Start()
        {
            if (hideAllOnStart)
            {
                HideAllIframes();
            }
        }
        
        public void RegisterIframe(IFrameController iframe)
        {
            if (iframe == null || registeredIframes.Contains(iframe))
                return;
                
            registeredIframes.Add(iframe);
            OnIframeRegistered?.Invoke(iframe);
            
            Debug.Log($"Iframe '{iframe.IframeName}' registered");
        }
        
        public void UnregisterIframe(IFrameController iframe)
        {
            if (iframe == null || !registeredIframes.Contains(iframe))
                return;
                
            registeredIframes.Remove(iframe);
            OnIframeUnregistered?.Invoke(iframe);
            
            if (activeIframe == iframe)
            {
                activeIframe = null;
                OnActiveIframeChanged?.Invoke(null);
            }
            
            Debug.Log($"Iframe '{iframe.IframeName}' unregistered");
        }
        
        public void SetActiveIframe(IFrameController iframe)
        {
            if (iframe == null || !registeredIframes.Contains(iframe))
                return;
                
            // Hide other iframes if multiple visible not allowed
            if (!allowMultipleVisible && activeIframe != null && activeIframe != iframe)
            {
                activeIframe.HideIframe();
            }
            
            activeIframe = iframe;
            OnActiveIframeChanged?.Invoke(iframe);
        }
        
        public void ShowIframe(IFrameController iframe)
        {
            if (iframe == null || !registeredIframes.Contains(iframe))
                return;
                
            SetActiveIframe(iframe);
            iframe.ShowIframe();
        }
        
        public void HideIframe(IFrameController iframe)
        {
            if (iframe == null || !registeredIframes.Contains(iframe))
                return;
                
            iframe.HideIframe();
            
            if (activeIframe == iframe)
            {
                activeIframe = null;
                OnActiveIframeChanged?.Invoke(null);
            }
        }
        
        public void ToggleIframe(IFrameController iframe)
        {
            if (iframe == null || !registeredIframes.Contains(iframe))
                return;
                
            if (iframe.IsVisible)
            {
                HideIframe(iframe);
            }
            else
            {
                ShowIframe(iframe);
            }
        }
        
        public void ShowAllIframes()
        {
            foreach (var iframe in registeredIframes)
            {
                iframe.ShowIframe();
            }
        }
        
        public void HideAllIframes()
        {
            foreach (var iframe in registeredIframes)
            {
                iframe.HideIframe();
            }
            
            activeIframe = null;
            OnActiveIframeChanged?.Invoke(null);
        }
        
        public void ReloadAllIframes()
        {
            foreach (var iframe in registeredIframes)
            {
                iframe.ReloadPage();
            }
        }
        
        public void DestroyAllIframes()
        {
            foreach (var iframe in registeredIframes)
            {
                iframe.DestroyIframe();
            }
            
            registeredIframes.Clear();
            activeIframe = null;
            OnActiveIframeChanged?.Invoke(null);
        }
        
        public IFrameController GetIframeByName(string name)
        {
            return registeredIframes.Find(iframe => iframe.IframeName == name);
        }
        
        public void LoadURLInIframe(string iframeName, string url)
        {
            var iframe = GetIframeByName(iframeName);
            if (iframe != null)
            {
                iframe.SetIframeURL(url);
            }
            else
            {
                Debug.LogWarning($"Iframe '{iframeName}' not found");
            }
        }
        
        public void ExecuteJavaScriptInIframe(string iframeName, string jsCode)
        {
            var iframe = GetIframeByName(iframeName);
            if (iframe != null)
            {
                iframe.ExecuteJavaScript(jsCode);
            }
            else
            {
                Debug.LogWarning($"Iframe '{iframeName}' not found");
            }
        }
        
        // Layout presets
        public void SetIframeToFullscreen(IFrameController iframe)
        {
            if (iframe == null) return;
            
            iframe.SetIframeRect(new Rect(0, 0, 100, 100));
        }
        
        public void SetIframeToHalfScreen(IFrameController iframe, bool leftSide = true)
        {
            if (iframe == null) return;
            
            Rect rect = leftSide ? new Rect(0, 0, 50, 100) : new Rect(50, 0, 50, 100);
            iframe.SetIframeRect(rect);
        }
        
        public void SetIframeToQuarterScreen(IFrameController iframe, int quadrant)
        {
            if (iframe == null) return;
            
            Rect rect = quadrant switch
            {
                0 => new Rect(0, 50, 50, 50), // Top-left
                1 => new Rect(50, 50, 50, 50), // Top-right
                2 => new Rect(0, 0, 50, 50), // Bottom-left
                3 => new Rect(50, 0, 50, 50), // Bottom-right
                _ => new Rect(0, 0, 50, 50)
            };
            
            iframe.SetIframeRect(rect);
        }
        
        // Getters
        public List<IFrameController> RegisteredIframes => new List<IFrameController>(registeredIframes);
        public IFrameController ActiveIframe => activeIframe;
        public bool AllowMultipleVisible 
        { 
            get => allowMultipleVisible; 
            set => allowMultipleVisible = value; 
        }
        
        // Editor helpers
        [ContextMenu("Hide All Iframes")]
        public void HideAllIframesEditor()
        {
            if (Application.isPlaying)
                HideAllIframes();
        }
        
        [ContextMenu("Show All Iframes")]
        public void ShowAllIframesEditor()
        {
            if (Application.isPlaying)
                ShowAllIframes();
        }
        
        [ContextMenu("Reload All Iframes")]
        public void ReloadAllIframesEditor()
        {
            if (Application.isPlaying)
                ReloadAllIframes();
        }
        
        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }
    }
}
