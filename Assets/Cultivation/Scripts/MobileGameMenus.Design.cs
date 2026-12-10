using System;
using UnityEngine;
public sealed partial class MobileGameMenus
{
 sealed class Entry {public string name,image,key,description;public int amount,index;public ArmorItem armor;public GemItem gem;}
 string Detail(string key){if(string.IsNullOrEmpty(profileJson))return "—";var m=System.Text.RegularExpressions.Regex.Match(profileJson,"\""+System.Text.RegularExpressions.Regex.Escape(key)+"\"\\s*:\\s*\"([^\"]*)\"");return m.Success?m.Groups[1].Value:"—";}
}
