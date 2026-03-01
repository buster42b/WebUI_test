using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System;

namespace UI
{
    public class UIManager : MonoBehaviour
    {
        [Header("UI Configuration")]
        [SerializeField] private List<ButtonPopupPair> buttonPopupPairs = new List<ButtonPopupPair>();
        
        [Header("Manager Settings")]
        [SerializeField] private bool hideAllOnStart = true;
        [SerializeField] private bool allowMultipleOpen = false;
        
        private PopUpWindow currentActiveWindow;
        private Dictionary<Button, PopUpWindow> buttonToPopupMap;
        
        [System.Serializable]
        public class ButtonPopupPair
        {
            public Button button;
            public PopUpWindow popupWindow;
            
            public bool IsValid()
            {
                return button != null && popupWindow != null;
            }
        }
        
        private void Awake()
        {
            InitializeManager();
        }
        
        private void Start()
        {
            if (hideAllOnStart)
            {
                HideAllWindows();
            }
        }
        
        private void InitializeManager()
        {
            buttonToPopupMap = new Dictionary<Button, PopUpWindow>();
            
            // Validate and setup button-popup pairs
            for (int i = buttonPopupPairs.Count - 1; i >= 0; i--)
            {
                var pair = buttonPopupPairs[i];
                
                if (!pair.IsValid())
                {
                    buttonPopupPairs.RemoveAt(i);
                    continue;
                }
                
                // Add to dictionary for quick lookup
                buttonToPopupMap[pair.button] = pair.popupWindow;
                
                // Setup button listener
                pair.button.onClick.AddListener(() => OnButtonClicked(pair.button));
            }
            
            if (buttonPopupPairs.Count == 0)
            {
                Debug.LogWarning("No valid button-popup pairs found in UIManager!");
            }
        }
        
        private void OnButtonClicked(Button clickedButton)
        {
            if (!buttonToPopupMap.TryGetValue(clickedButton, out PopUpWindow targetWindow))
            {
                Debug.LogError($"Button clicked but no popup window found in mapping!");
                return;
            }
            
            ToggleWindow(targetWindow);
        }
        
        public void ShowWindow(PopUpWindow window)
        {
            if (window == null)
            {
                Debug.LogError("Cannot show null window!");
                return;
            }
            
            // If multiple windows aren't allowed, hide current active window
            if (!allowMultipleOpen && currentActiveWindow != null && currentActiveWindow != window)
            {
                currentActiveWindow.HideWindow();
            }
            
            window.ShowWindow();
            currentActiveWindow = window;
        }
        
        public void HideWindow(IPopUpWindow window)
        {
            if (window == null)
            {
                Debug.LogError("Cannot hide null window!");
                return;
            }
            
            window.HideWindow();
            
            if (currentActiveWindow == window)
            {
                currentActiveWindow = null;
            }
        }
        
        public void ToggleWindow(PopUpWindow window)
        {
            if (window == null)
            {
                Debug.LogError("Cannot toggle null window!");
                return;
            }
            
            // Check if the window is currently visible (this requires a way to check visibility)
            // Since IPopUpWindow doesn't have IsVisible, we'll track it manually or use PopUpWindow cast
            if (window is PopUpWindow popupWindow)
            {
                if (popupWindow.IsWindowVisible())
                {
                    HideWindow(window);
                }
                else
                {
                    ShowWindow(window);
                }
            }
            else
            {
                // For non-PopUpWindow implementations, just show it
                ShowWindow(window);
            }
        }
        
        public void HideAllWindows()
        {
            foreach (var pair in buttonPopupPairs)
            {
                if (pair.popupWindow != null)
                {
                    pair.popupWindow.HideWindow();
                }
            }
            
            currentActiveWindow = null;
            Debug.Log("Hidden all windows");
        }
        
        public IPopUpWindow GetCurrentActiveWindow()
        {
            return currentActiveWindow;
        }
        
        public IPopUpWindow GetWindowForButton(Button button)
        {
            buttonToPopupMap.TryGetValue(button, out PopUpWindow window);
            return window;
        }
        
        public Button GetButtonForWindow(IPopUpWindow window)
        {
            foreach (var pair in buttonPopupPairs)
            {
                if (pair.popupWindow == window)
                {
                    return pair.button;
                }
            }
            return null;
        }
        
        public List<ButtonPopupPair> GetAllPairs()
        {
            return new List<ButtonPopupPair>(buttonPopupPairs);
        }
        
        public bool IsWindowActive(IPopUpWindow window)
        {
            return currentActiveWindow == window;
        }
        
        // Editor helper methods
        [ContextMenu("Hide All Windows")]
        public void HideAllWindowsEditor()
        {
            if (Application.isPlaying)
                HideAllWindows();
        }
        
        [ContextMenu("Validate Pairs")]
        public void ValidatePairsEditor()
        {
            if (Application.isPlaying)
                return;
                
            int validCount = 0;
            for (int i = 0; i < buttonPopupPairs.Count; i++)
            {
                if (buttonPopupPairs[i].IsValid())
                    validCount++;
            }
            
            Debug.Log($"Validation complete: {validCount}/{buttonPopupPairs.Count} pairs are valid");
        }
        
        private void OnDestroy()
        {
            // Clean up button listeners
            foreach (var pair in buttonPopupPairs)
            {
                if (pair.button != null)
                {
                    pair.button.onClick.RemoveAllListeners();
                }
            }
        }
    }
}
