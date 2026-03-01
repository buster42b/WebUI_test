using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using TMPro;
using System.Collections.Generic;
using System.IO;
using System;
using System.Collections;

public class OilDataGridGeneratorSimple : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject gridContainer;
    [SerializeField] private string csvFileName = "Oildata.csv";
    
    [Header("Grid Settings")]
    [SerializeField] private float rowHeight = 40f;
    [SerializeField] private float rowSpacing = 5f;
    [SerializeField] private int fontSize = 14;
    [SerializeField] private TMP_FontAsset tmpFont;
    [SerializeField] private Color backgroundColor = new Color(0.95f, 0.95f, 0.95f, 1f);
    [SerializeField] private Color alternateBackgroundColor = new Color(0.85f, 0.85f, 0.85f, 1f);
    [SerializeField] private string columnHeader1 = "Column 1";
    [SerializeField] private string columnHeader2 = "Column 2";
    
    private List<GameObject> generatedRows = new List<GameObject>();
    
    void Start()
    {
        if (gridContainer == null)
        {
            Debug.LogError("Grid container not assigned!");
            return;
        }
        
        GenerateGridFromCSV();
    }
    
    public void GenerateGridFromCSV()
    {
        ClearExistingGrid();
        
        // WebGL-compatible file loading
        if (Application.platform == RuntimePlatform.WebGLPlayer)
        {
            StartCoroutine(LoadCSVFromWebGL());
        }
        else
        {
            LoadCSVFromStandalone();
        }
    }
    
    private IEnumerator LoadCSVFromWebGL()
    {
        string csvPath = Path.Combine(Application.streamingAssetsPath, csvFileName);
        UnityWebRequest request = UnityWebRequest.Get(csvPath);
        
        yield return request.SendWebRequest();
        
        if (request.result == UnityWebRequest.Result.Success)
        {
            ProcessCSVContent(request.downloadHandler.text);
        }
        else
        {
            Debug.LogError($"Failed to load CSV file in WebGL: {request.error}");
        }
    }
    
    private void LoadCSVFromStandalone()
    {
        // Try to find the CSV file in different locations
        string[] possiblePaths = {
            Path.Combine(Application.streamingAssetsPath, csvFileName),
            Path.Combine(Application.dataPath, csvFileName),
            Path.Combine(Application.persistentDataPath, csvFileName),
            Path.Combine(Application.dataPath, "Resources", csvFileName)
        };
        
        string csvPath = null;
        foreach (string path in possiblePaths)
        {
            if (File.Exists(path))
            {
                csvPath = path;
                break;
            }
        }
        
        if (csvPath == null)
        {
            Debug.LogError($"CSV file not found: {csvFileName}. Checked in StreamingAssets, Assets root, PersistentDataPath, and Resources folders.");
            return;
        }
        
        try
        {
            string[] lines = File.ReadAllLines(csvPath);
            string csvContent = string.Join("\n", lines);
            ProcessCSVContent(csvContent);
        }
        catch (Exception e)
        {
            Debug.LogError($"Error reading CSV file: {e.Message}");
        }
    }
    
    private void ProcessCSVContent(string csvContent)
    {
        try
        {
            string[] lines = csvContent.Split('\n');
            int validRowCount = 0;
            
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                
                // Skip empty lines
                if (string.IsNullOrEmpty(line))
                    continue;
                
                // Parse CSV line (format: "Value1;Value2")
                string[] parts = line.Split(';');
                
                if (parts.Length >= 2)
                {
                    string value1 = parts[0].Trim();
                    string value2 = parts[1].Trim();
                    
                    CreateDataRow(value1, value2, validRowCount);
                    validRowCount++;
                }
                else
                {
                    Debug.LogWarning($"Invalid CSV format at line {i + 1}: {line}");
                }
            }
            
            // Adjust container size
            AdjustContainerSize();
        }
        catch (Exception e)
        {
            Debug.LogError($"Error processing CSV content: {e.Message}");
        }
    }
    
    private void CreateDataRow(string value1, string value2, int rowIndex)
    {
        // Create row GameObject
        GameObject row = new GameObject($"DataRow_{rowIndex}");
        row.transform.SetParent(gridContainer.transform, false);
        
        // Set up RectTransform
        RectTransform rowRect = row.AddComponent<RectTransform>();
        rowRect.anchorMin = new Vector2(0, 1);
        rowRect.anchorMax = new Vector2(1, 1);
        rowRect.pivot = new Vector2(0, 1);
        rowRect.sizeDelta = new Vector2(0, rowHeight);
        
        // Position the row
        float yOffset = -rowIndex * (rowHeight + rowSpacing);
        rowRect.anchoredPosition = new Vector2(0, yOffset);
        
        // Add background image
        Image backgroundImage = row.AddComponent<Image>();
        backgroundImage.color = rowIndex % 2 == 0 ? backgroundColor : alternateBackgroundColor;
        
        // Create first column text
        GameObject column1Text = CreateTextElement(value1, "Column1Text");
        column1Text.transform.SetParent(row.transform, false);
        
        RectTransform column1Rect = column1Text.GetComponent<RectTransform>();
        column1Rect.anchorMin = new Vector2(0, 0);
        column1Rect.anchorMax = new Vector2(0.5f, 1);
        column1Rect.offsetMin = new Vector2(10, 2);
        column1Rect.offsetMax = new Vector2(-5, -2);
        
        TextMeshProUGUI column1TextComponent = column1Text.GetComponent<TextMeshProUGUI>();
        column1TextComponent.alignment = TextAlignmentOptions.Left;
        
        // Create second column text
        GameObject column2Text = CreateTextElement(value2, "Column2Text");
        column2Text.transform.SetParent(row.transform, false);
        
        RectTransform column2Rect = column2Text.GetComponent<RectTransform>();
        column2Rect.anchorMin = new Vector2(0.5f, 0);
        column2Rect.anchorMax = new Vector2(1, 1);
        column2Rect.offsetMin = new Vector2(5, 2);
        column2Rect.offsetMax = new Vector2(-10, -2);
        
        TextMeshProUGUI column2TextComponent = column2Text.GetComponent<TextMeshProUGUI>();
        column2TextComponent.alignment = TextAlignmentOptions.Right;
        
        generatedRows.Add(row);
    }
    
    private GameObject CreateTextElement(string text, string objectName)
    {
        GameObject textObj = new GameObject(objectName);
        
        RectTransform rectTransform = textObj.AddComponent<RectTransform>();
        
        TextMeshProUGUI textComponent = textObj.AddComponent<TextMeshProUGUI>();
        textComponent.text = text;
        textComponent.fontSize = fontSize;
        textComponent.color = Color.black;
        
        // Use assigned font or fallback to default
        if (tmpFont != null)
        {
            textComponent.font = tmpFont;
        }
        
        textComponent.enableAutoSizing = true;
        textComponent.fontSizeMin = 10;
        textComponent.fontSizeMax = fontSize;
        
        return textObj;
    }
    
    private void AdjustContainerSize()
    {
        if (gridContainer != null)
        {
            RectTransform containerRect = gridContainer.GetComponent<RectTransform>();
            if (containerRect != null)
            {
                float totalHeight = generatedRows.Count * (rowHeight + rowSpacing) - rowSpacing;
                containerRect.sizeDelta = new Vector2(containerRect.sizeDelta.x, totalHeight);
            }
        }
    }
    
    public void ClearExistingGrid()
    {
        foreach (GameObject row in generatedRows)
        {
            if (row != null)
            {
                DestroyImmediate(row);
            }
        }
        
        generatedRows.Clear();
        
        // Also destroy any existing children in the container (except our generated ones)
        if (gridContainer != null)
        {
            for (int i = gridContainer.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = gridContainer.transform.GetChild(i);
                if (child.name.StartsWith("DataRow_"))
                {
                    DestroyImmediate(child.gameObject);
                }
            }
        }
    }
    
    public void RefreshGrid()
    {
        GenerateGridFromCSV();
    }
    
    // Editor helper methods
    [ContextMenu("Generate Grid")]
    void GenerateGridInEditor()
    {
        if (Application.isPlaying)
            return;
            
        GenerateGridFromCSV();
    }
    
    [ContextMenu("Clear Grid")]
    void ClearGridInEditor()
    {
        if (Application.isPlaying)
            return;
            
        ClearExistingGrid();
    }
}
