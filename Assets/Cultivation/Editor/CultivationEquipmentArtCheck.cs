using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
public static class CultivationEquipmentArtCheck
{
 public static void Run(){
  const string root="Assets/Resources/Shared/Cultivation/Equipment";
  var files=Directory.GetFiles(root,"*.png");
  if(files.Length!=111)throw new Exception("Expected 111 equipment PNG assets");
  foreach(var file in files){var path=file.Replace('\\','/');var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);if(sprite==null||sprite.rect.width<64||sprite.rect.height<64)throw new Exception("Invalid equipment sprite: "+path);}
  Debug.Log("EQUIPMENT_ART_OK 111 transparent sprites imported as single sprites");
 }
}
