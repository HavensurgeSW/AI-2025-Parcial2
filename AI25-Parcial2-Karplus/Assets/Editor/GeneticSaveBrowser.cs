using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

//public class GeneticSaveBrowser : EditorWindow
//{
//    Vector2 scrollPos;
//    string savesDir => Path.Combine(Application.persistentDataPath, "genetic_saves");
//    List<string> files = new List<string>();
//    List<GeneticSaveData> metas = new List<GeneticSaveData>();
//    static string pendingLoadFile = null;

//    [MenuItem("Window/Genetic Saves")]
//    public static void ShowWindow()
//    {
//        GetWindow<GeneticSaveBrowser>("Genetic Saves");
//    }

//    void OnEnable()
//    {
//        RefreshList();
//        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
//        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
//    }

//    void OnDisable()
//    {
//        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
//    }

//    void RefreshList()
//    {
//        files.Clear();
//        metas.Clear();

//        if (!Directory.Exists(savesDir))
//            return;

//        foreach (var f in Directory.GetFiles(savesDir, "*.json"))
//        {
//            files.Add(Path.GetFileName(f));

//            try
//            {
//                var meta = GeneticSaveLoad.Load(f);
//                metas.Add(meta);
//            }
//            catch (Exception ex)
//            {
//                Debug.LogWarning($"Failed to read save '{f}': {ex.Message}");
//                metas.Add(null);
//            }
//        }
//    }

//    void OnGUI()
//    {
//        EditorGUILayout.LabelField("Save folder:", savesDir);
//        EditorGUILayout.Space();

//        EditorGUILayout.BeginHorizontal();
//        if (GUILayout.Button("Refresh")) RefreshList();
//        if (GUILayout.Button("Open Folder")) EditorUtility.RevealInFinder(savesDir);
//        EditorGUILayout.EndHorizontal();

//        EditorGUILayout.Space();

//        if (files.Count == 0)
//        {
//            EditorGUILayout.HelpBox("No save files found.", MessageType.Info);
//            return;
//        }

//        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

//        for (int i = 0; i < files.Count; i++)
//        {
//            EditorGUILayout.BeginVertical("box");
//            EditorGUILayout.LabelField(files[i], EditorStyles.boldLabel);

//            GeneticSaveData meta = metas.Count > i ? metas[i] : null;
//            if (meta != null)
//            {
//                EditorGUILayout.LabelField("Generation", meta.generation.ToString());
//                EditorGUILayout.LabelField("GenesCount", meta.genesCount.ToString());
//                EditorGUILayout.LabelField("Best Fitness", meta.bestFitness.ToString("F3"));
//                EditorGUILayout.LabelField("Avg Fitness", meta.averageFitness.ToString("F3"));
//                EditorGUILayout.LabelField("GA Params", $"elite={meta.eliteCount} mutChance={meta.mutationChance:F3} mutRate={meta.mutationRate:F3}");
//            }
//            else
//            {
//                EditorGUILayout.LabelField("Invalid or unreadable metadata.");
//            }

//            EditorGUILayout.BeginHorizontal();
//            // Load (requires play mode)
//            if (GUILayout.Button("Load (Play Mode)"))
//            {
//                if (EditorApplication.isPlaying)
//                {
//                    bool ok = PopulationManager.Instance != null && PopulationManager.Instance.LoadSavedPopulation(files[i]);
//                    if (!ok) Debug.LogError("LoadSavedPopulation failed. Make sure PopulationManager is present in scene and method succeeded.");
//                }
//                else
//                {
//                    EditorUtility.DisplayDialog("Play Mode required", "Enter Play Mode first to load a population (or use Play & Load).", "OK");
//                }
//            }

//            // Play & Load
//            if (GUILayout.Button("Play & Load"))
//            {
//                // set pending file and enter play mode; OnPlayModeStateChanged will load after entering play mode
//                pendingLoadFile = files[i];
//                EditorApplication.isPlaying = true;
//            }

//            // Delete
//            if (GUILayout.Button("Delete"))
//            {
//                string full = Path.Combine(savesDir, files[i]);
//                if (EditorUtility.DisplayDialog("Delete save?", files[i], "Delete", "Cancel"))
//                {
//                    File.Delete(full);
//                    RefreshList();
//                    GUIUtility.ExitGUI();
//                }
//            }

//            EditorGUILayout.EndHorizontal();
//            EditorGUILayout.EndVertical();
//            EditorGUILayout.Space();
//        }

//        EditorGUILayout.EndScrollView();
//    }

//    void OnPlayModeStateChanged(PlayModeStateChange state)
//    {
//        if (state == PlayModeStateChange.EnteredPlayMode && !string.IsNullOrEmpty(pendingLoadFile))
//        {
//            // Attempt load once we're in Play Mode
//            try
//            {
//                bool ok = PopulationManager.Instance != null && PopulationManager.Instance.LoadSavedPopulation(pendingLoadFile);
//                if (!ok)
//                    Debug.LogError($"Failed to LoadSavedPopulation('{pendingLoadFile}').");
//                else
//                    Debug.Log($"Loaded saved population: {pendingLoadFile}");
//            }
//            catch (Exception ex)
//            {
//                Debug.LogException(ex);
//            }
//            finally
//            {
//                pendingLoadFile = null;
//            }
//        }
//    }
//}