using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

namespace UI
{
    public class PopUpWindow : MonoBehaviour, IPopUpWindow
    {
        [SerializeField] protected GameObject windowPanel;
        [SerializeField] protected Button closeButton;
       
        [SerializeField] protected bool startHidden = true;
        [SerializeField] protected bool hideOnClose = true;
        
        [SerializeField] protected float showDuration = 0.5f;
        [SerializeField] protected float hideDuration = 0.3f;
        [SerializeField] protected Ease showEase = Ease.OutBack;
        [SerializeField] protected Ease hideEase = Ease.InBack;
        
        protected bool isVisible = false;
        protected Vector3 originalScale;

        protected virtual void Awake()
        {
            InitializeComponents();
            StoreOriginalScale();
        }

        protected virtual void Start()
        {
            if (startHidden)
            {
                HideWindow();
            }
            else
            {
                ShowWindow();
            }
        }

        protected virtual void InitializeComponents()
        {
            if (windowPanel == null)
                windowPanel = gameObject;
                
            if (closeButton != null)
            {
                closeButton.onClick.AddListener(CloseWindow);
            }
        }
        
        protected virtual void StoreOriginalScale()
        {
            if (windowPanel != null)
            {
                originalScale = windowPanel.transform.localScale;
            }
        }

        public virtual void ShowWindow()
        {
            if (windowPanel != null)
            {
                windowPanel.SetActive(true);
                windowPanel.transform.localScale = Vector3.zero;
                
                windowPanel.transform.DOScale(originalScale, showDuration)
                    .SetEase(showEase)
                    .OnComplete(() => {
                        isVisible = true;
                        OnWindowShown();
                    });
            }
        }

        public virtual void HideWindow()
        {
            if (windowPanel != null)
            {
                windowPanel.transform.DOScale(Vector3.zero, hideDuration)
                    .SetEase(hideEase)
                    .OnComplete(() => {
                        windowPanel.SetActive(false);
                        isVisible = false;
                        OnWindowHidden();
                    });
            }
        }

        public virtual void UpdateWindow()
        {
            if (isVisible)
            {
                OnWindowUpdate();
            }
        }

        public virtual void CloseWindow()
        {
            if (hideOnClose)
            {
                HideWindow();
            }
            else
            {
                Destroy(gameObject);
            }
            
            OnWindowClosed();
        }

        protected virtual void OnWindowShown() { }
        protected virtual void OnWindowHidden() { }
        protected virtual void OnWindowUpdate() { }
        protected virtual void OnWindowClosed() { }

        public virtual bool IsWindowVisible()
        {
            return isVisible;
        }
    }
}
