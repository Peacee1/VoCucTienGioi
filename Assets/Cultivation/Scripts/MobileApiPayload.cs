using System;
using UnityEngine;

public static class MobileApiPayload
{
 [Serializable] sealed class ErrorBody { public string error; }
 public static bool IsObject(string json)
 {
  if(string.IsNullOrWhiteSpace(json))return false;string body=json.Trim();
  if(body.Length<2||body[0]!='{'||body[body.Length-1]!='}'||body.Length>2*1024*1024)return false;
  try{JsonUtility.FromJson<ErrorBody>(body);return true;}catch(ArgumentException){return false;}
 }
 public static string Error(string json,string fallback)
 {
  if(!IsObject(json))return fallback;
  try{var error=JsonUtility.FromJson<ErrorBody>(json);return string.IsNullOrWhiteSpace(error?.error)?fallback:error.error;}catch(ArgumentException){return fallback;}
 }
}
