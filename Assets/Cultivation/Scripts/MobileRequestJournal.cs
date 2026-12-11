using System;
using System.Text.RegularExpressions;
using UnityEngine;

// Only inventory intent is persisted. Authentication and server state never enter this journal.
public static class MobileRequestJournal
{
 [Serializable] public sealed class Pending { public string route,json,requestId; }
 static string Key(string account)=>"Mobile.Inventory.Pending.v1."+(account??"").Trim().ToLowerInvariant();
 public static bool Supports(string route)=>route!=null&&(route.StartsWith("bag/use/",StringComparison.Ordinal)||route.StartsWith("bag/merge-mount/",StringComparison.Ordinal)||route.StartsWith("bag/discard/",StringComparison.Ordinal)||route.StartsWith("equipment/armor/enhance/",StringComparison.Ordinal)||route.StartsWith("equipment/armor/star/",StringComparison.Ordinal)||route=="equipment/armor/star-weapon"||route.StartsWith("equipment/armor/merge/",StringComparison.Ordinal)||route.StartsWith("equipment/gem/merge/",StringComparison.Ordinal));
 public static Pending Load(string account)
 {
  string value=PlayerPrefs.GetString(Key(account),"");if(string.IsNullOrEmpty(value))return null;
  Pending pending;try{pending=JsonUtility.FromJson<Pending>(value);}catch(ArgumentException){throw new InvalidOperationException("Không đọc được giao dịch đang chờ xác nhận. Vui lòng liên hệ hỗ trợ.");}
  if(pending==null||!Supports(pending.route)||!Regex.IsMatch(pending.requestId??"",@"^[0-9a-f]{32}$")||!MobileApiPayload.IsObject(pending.json))throw new InvalidOperationException("Giao dịch đang chờ xác nhận không hợp lệ. Vui lòng liên hệ hỗ trợ.");
  return pending;
 }
 public static Pending Prepare(string account,string route,string json)
 {
  if(string.IsNullOrWhiteSpace(account))throw new InvalidOperationException("Hãy đăng nhập lại trước khi thay đổi vật phẩm.");
  var saved=Load(account);if(saved!=null)return saved;
  if(!Supports(route)||!MobileApiPayload.IsObject(json))throw new ArgumentException("Invalid inventory request.");
  var pending=new Pending{route=route,json=json,requestId=Guid.NewGuid().ToString("N")};
  PlayerPrefs.SetString(Key(account),JsonUtility.ToJson(pending));PlayerPrefs.Save();return pending;
 }
 public static string Body(Pending pending)
 {
  string body=pending.json.Trim();return body.Substring(0,body.Length-1)+(!string.IsNullOrWhiteSpace(body.Substring(1,body.Length-2))?",":"")+"\"requestId\":\""+pending.requestId+"\"}";
 }
 public static void Complete(string account,Pending expected)
 {
  var pending=Load(account);if(pending==null||pending.requestId!=expected.requestId)return;
  PlayerPrefs.DeleteKey(Key(account));PlayerPrefs.Save();
 }
 // Authentication/rate limits and transient failures do not settle an earlier uncertain commit.
 public static bool IsDefinitiveRejection(long code)=>code==400||code==404||code==409||code==410||code==422;
}
