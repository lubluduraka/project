using System;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using MistAndEcho.Player;
using MistAndEcho.Interaction;
public static class PhotoPreflight {
 public static void Check(){
 const string dir="Assets/Prototypes/ZG03_Darkroom/ZG03_Darkroom";
 if(!AssetDatabase.LoadAssetAtPath<SceneAsset>(dir+".unity"))throw new Exception("Missing darkroom scene");
 EditorSceneManager.OpenScene(dir+".unity");
 var root=AssetDatabase.LoadAssetAtPath<GameObject>(dir+".prefab");
 if(!root || !root.GetComponentInChildren<InteractionSensor>() || !root.GetComponentInChildren<MemoryFlashController>().echoModeEnabled || !root.GetComponentInChildren<ThirdPersonMover>())throw new Exception("Missing player wiring");
 foreach(var component in root.GetComponentsInChildren<Component>(true))if(!component)throw new Exception("Missing script");
 Debug.Log("DARKROOM PREFAB PASS");
 }
}
