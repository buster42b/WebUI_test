using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.IO;
using System;

public class OilDataGridGenerator : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject gridContainer;
    [SerializeField] private GameObject dataRowPrefab;
    [SerializeField] private string csvFileName = "Oildata.csv";
    
    [Header("Grid Settings")]
    [SerializeField] private float rowSpacing = 10f;
    [SerializeField] private float columnWidth = 200f;
    [SerializeField] private Font headerFont;
    [SerializeField] private Font dataFont;
    [SerializeField] private int fontSize = 16;
    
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
        
        string csvPath = Path.Combine(Application.streamingAssetsPath, csvFileName);
        
        // Try different paths to find the CSV file
        if (!File.Exists(csvPath))
        {
            csvPath = Path.Combine(Application.dataPath, csvFileName);
        }
        
        if (!File.Exists(csvPath))
        {
            csvPath = Path.Combine(Application.dataPath, "Resources", csvFileName);
        }
        
        if (!File.Exists(csvPath))
        {
            Debug.LogError($"CSV file not found: {csvFileName}");
            return;
        }
        
        try
        {
            string[] lines = File.ReadAllLines(csvPath);
            
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                
                // Skip empty lines
                if (string.IsNullOrEmpty(line))
                    continue;
                
                // Parse CSV line (format: "Country;Value")
                string[] parts = line.Split(';');
                
                if (parts.Length >= 2)
                {
                    string country = parts[0].Trim();
                    string value = parts[1].Trim();
                    
                    CreateDataRow(country, value, i);
                }
            }
            
            Debug.Log($"Generated grid with {generatedRows.Count} rows from {csvFileName}");
        }
        catch (Exception e)
        {
            Debug.LogError($"Error reading CSV file: {e.Message}");
        }
    }
    
    private void CreateDataRow(string country, string value, int rowIndex)
    {
        GameObject row;
        
        if (dataRowPrefab != null)
        {
            row = Instantiate(dataRowPrefab, gridContainer.transform);
        }
        else
        {
            row = CreateDefaultRow();
        }
        
        row.name = $"DataRow_{rowIndex}";
        
        // Position the row
        RectTransform rowRect = row.GetComponent<RectTransform>();
        rowRect.anchoredPosition = new Vector2(0, -rowIndex * (rowRect.rect.height + rowSpacing));
        
        // Create country text
        GameObject countryTextObj = CreateTextObject("Country", country);
        countryTextObj.transform.SetParent(row.transform, false);
        
        RectTransform countryRect = countryTextObj.GetComponent<RectTransform>();
        countryRect.anchorMin = new Vector2(0, 0);
        countryRect.anchorMax = new Vector2(0.5f, 1);
        countryRect.offsetMin = new Vector2(10, 0);
        countryRect.offsetMax = new Vector2(-10, 0);
        
        // Create value text
        GameObject valueTextObj = CreateTextObject("Value", value);
        valueTextObj.transform.SetParent(row.transform, false);
        
        RectTransform valueRect = valueTextObj.GetComponent<RectTransform>();
        valueRect.anchorMin = new Vector2(0.5f, 0);
        valueRect.anchorMax = new Vector2(1, 1);
        valueRect.offsetMin = new Vector2(10, 0);
        valueRect.offsetMax = new Vector2(-10, 0);
        
        generatedRows.Add(row);
    }
    
    private GameObject CreateDefaultRow()
    {
        GameObject row = new GameObject("DataRow");
        RectTransform rectTransform = row.AddComponent<RectTransform>();
        rectTransform.SetParent(gridContainer.transform, false);
        
        // Set row size
        rectTransform.anchorMin = new Vector2(0, 1);
        rectTransform.anchorMax = new Vector2(1, 1);
        rectTransform.pivot = new Vector2(0, 1);
        rectTransform.sizeDelta = new Vector2(0, 40f);
        
        // Add background
        Image background = row.AddComponent<Image>();
        background.color = generatedRows.Count % 2 == 0 ? new Color(0.9f, 0.9f, 0.9f, 0.5f) : new Color(0.8f, 0.8f, 0.8f, 0.5f);
        
        return row;
    }
    
    private GameObject CreateTextObject(string name, string text)
    {
        GameObject textObj = new GameObject(name);
        
        TextMeshProUGUI textComponent = textObj.AddComponent<TextMeshProUGUI>();
        textComponent.text = text;
        textComponent.fontSize = fontSize;
        textComponent.color = Color.black;
        textComponent.alignment = TextAlignmentOptions.Left;
        
        // Set font if specified
        if (name == "Country" && headerFont != null)
        {
            // For TMP, you would use TMP_FontAsset instead of Font
            // textComponent.font = headerFont; // This would need to be a TMP_FontAsset
        }
        
        return textObj;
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
        
        // Also destroy any existing children in the container
        if (gridContainer != null)
        {
            for (int i = gridContainer.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = gridContainer.transform.GetChild(i);
                DestroyImmediate(child.gameObject);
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
