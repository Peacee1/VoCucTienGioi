using System;
using UnityEngine;

// One account-scoped bag snapshot serves menus and quests; no authentication data is cached.
public static class MobileBagSnapshot
{
 public static event Action<string> Changed;
 static string account,json;static float updatedAt=-1000;static long issued,accepted,pending;static float requestedAt;
 public static long Begin(){requestedAt=Time.realtimeSinceStartup;pending=++issued;return pending;}
 public static bool IsFetching=>pending!=0&&Time.realtimeSinceStartup-requestedAt<26;
 public static void End(long sequence){if(pending==sequence)pending=0;}
 public static bool Publish(string user,string payload,long sequence)
 {
  if(string.IsNullOrEmpty(user)||user!=(MobileEntry.Username??PlayerPrefs.GetString("MobileEntry.Username",""))||!MobileApiPayload.IsObject(payload))return false;
  if(account==user&&sequence<accepted)return false;
  account=user;json=payload;accepted=sequence;updatedAt=Time.realtimeSinceStartup;
  var listeners=Changed;if(listeners!=null)foreach(Action<string> listener in listeners.GetInvocationList()){try{listener(payload);}catch(Exception e){Debug.LogWarning("Bag listener could not refresh: "+e.GetType().Name);}}
  return true;
 }
 public static bool TryGet(string user,float maxAge,out string payload)
 {
  bool valid=account==user&&!string.IsNullOrEmpty(json)&&Time.realtimeSinceStartup-updatedAt<=maxAge;payload=valid?json:null;return valid;
 }
}
