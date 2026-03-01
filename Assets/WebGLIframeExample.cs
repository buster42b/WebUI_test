using UnityEngine;
using UnityEngine.UI;
using UI;

namespace Examples
{
    public class WebGLIframeExample : MonoBehaviour
    {
        [Header("Iframe Setup")]
        [SerializeField] private IFrameController iframeController;
        [SerializeField] private WebGLIframeManager iframeManager;
        
        [Header("UI Controls")]
        [SerializeField] private Button loadGoogleButton;
        [SerializeField] private Button loadYouTubeButton;
        [SerializeField] private Button toggleVisibilityButton;
        [SerializeField] private Button reloadButton;
        [SerializeField] private InputField urlInputField;
        [SerializeField] private Button loadCustomUrlButton;
        
        [Header("Layout Options")]
        [SerializeField] private Button fullscreenButton;
        [SerializeField] private Button halfScreenButton;
        [SerializeField] private Button quarterScreenButton;
        
        private void Start()
        {
            InitializeComponents();
            SetupEventListeners();
            
            // Register iframe with manager
            if (iframeManager != null && iframeController != null)
            {
                iframeManager.RegisterIframe(iframeController);
            }
        }
        
        private void InitializeComponents()
        {
            // Find components if not assigned
            if (iframeController == null)
                iframeController = GetComponent<IFrameController>();
                
            if (iframeManager == null)
                iframeManager = WebGLIframeManager.Instance;
                
            if (urlInputField != null)
                urlInputField.text = "https://www.google.com";
        }
        
        private void SetupEventListeners()
        {
            // URL loading buttons
            if (loadGoogleButton != null)
                loadGoogleButton.onClick.AddListener(() => LoadURL("https://www.google.com"));
                
            if (loadYouTubeButton != null)
                loadYouTubeButton.onClick.AddListener(() => LoadURL("https://www.youtube.com"));
                
            if (loadCustomUrlButton != null && urlInputField != null)
                loadCustomUrlButton.onClick.AddListener(() => LoadURL(urlInputField.text));
            
            // Control buttons
            if (toggleVisibilityButton != null)
                toggleVisibilityButton.onClick.AddListener(() => ToggleVisibility());
                
            if (reloadButton != null)
                reloadButton.onClick.AddListener(() => ReloadPage());
            
            // Layout buttons
            if (fullscreenButton != null)
                fullscreenButton.onClick.AddListener(() => SetFullscreenLayout());
                
            if (halfScreenButton != null)
                halfScreenButton.onClick.AddListener(() => SetHalfScreenLayout());
                
            if (quarterScreenButton != null)
                quarterScreenButton.onClick.AddListener(() => SetQuarterScreenLayout());
        }
        
        public void LoadURL(string url)
        {
            if (iframeController != null)
            {
                if (!string.IsNullOrEmpty(url))
                {
                    if (!url.StartsWith("http://") && !url.StartsWith("https://"))
                    {
                        url = "https://" + url;
                    }
                    
                    iframeController.InitializeIframe(url);
                    Debug.Log($"Loading URL: {url}");
                }
                else
                {
                    Debug.LogWarning("URL is empty");
                }
            }
            else
            {
                Debug.LogWarning("IFrameController not assigned");
            }
        }
        
        public void ToggleVisibility()
        {
            if (iframeController != null)
            {
                iframeController.ToggleIframe();
                Debug.Log($"Iframe visibility toggled. Now visible: {iframeController.IsVisible}");
            }
        }
        
        public void ReloadPage()
        {
            if (iframeController != null)
            {
                iframeController.ReloadPage();
                Debug.Log("Page reloaded");
            }
        }
        
        public void SetFullscreenLayout()
        {
            if (iframeManager != null && iframeController != null)
            {
                iframeManager.SetIframeToFullscreen(iframeController);
                Debug.Log("Iframe set to fullscreen");
            }
        }
        
        public void SetHalfScreenLayout()
        {
            if (iframeManager != null && iframeController != null)
            {
                iframeManager.SetIframeToHalfScreen(iframeController, true);
                Debug.Log("Iframe set to half screen (left)");
            }
        }
        
        public void SetQuarterScreenLayout()
        {
            if (iframeManager != null && iframeController != null)
            {
                iframeManager.SetIframeToQuarterScreen(iframeController, 0);
                Debug.Log("Iframe set to quarter screen (top-left)");
            }
        }
        
        public void ExecuteJavaScriptExample()
        {
            if (iframeController != null)
            {
                // Example: Change background color of the loaded page
                string jsCode = "document.body.style.backgroundColor = 'lightblue';";
                iframeController.ExecuteJavaScript(jsCode);
                Debug.Log("Executed JavaScript example");
            }
        }
        
        private void OnDestroy()
        {
            // Clean up event listeners
            if (loadGoogleButton != null)
                loadGoogleButton.onClick.RemoveAllListeners();
                
            if (loadYouTubeButton != null)
                loadYouTubeButton.onClick.RemoveAllListeners();
                
            if (loadCustomUrlButton != null)
                loadCustomUrlButton.onClick.RemoveAllListeners();
                
            if (toggleVisibilityButton != null)
                toggleVisibilityButton.onClick.RemoveAllListeners();
                
            if (reloadButton != null)
                reloadButton.onClick.RemoveAllListeners();
                
            if (fullscreenButton != null)
                fullscreenButton.onClick.RemoveAllListeners();
                
            if (halfScreenButton != null)
                halfScreenButton.onClick.RemoveAllListeners();
                
            if (quarterScreenButton != null)
                quarterScreenButton.onClick.RemoveAllListeners();
        }
    }
}
