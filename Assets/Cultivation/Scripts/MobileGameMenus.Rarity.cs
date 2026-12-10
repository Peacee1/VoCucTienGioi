using UnityEngine;using UnityEngine.UI;
public sealed partial class MobileGameMenus {
 readonly Texture2D[] raritySlotTextures=new Texture2D[7];
 static readonly string[] raritySlotNames={"Xam","Luc","Lam","Tim","Cam","Do","Vang"};
 [System.Serializable] class RaritySlotConfig {public int[] tierToRarity;}
 RaritySlotConfig raritySlotConfig;
 static int ConsumableRarityTier(string key)=>key switch {"equipment7"=>7,"mount"=>2,"alienMount"=>4,"mountBox3"=>6,"mountBox4" or "mountBox5"=>8,"mountBox7" or "mountBox6" or "equipment10"=>10,_=>0};
 void ApplyItemRarity(Transform slot,int tier){
  var image=slot.GetComponent<RawImage>();if(!image)return;image.material=null;image.color=Color.white;image.uvRect=new Rect(0,0,1,1);
  if(tier<1||tier>10){image.texture=GameResources.Load<Texture2D>("Mobile/UI/Inventory/InventorySlot");image.uvRect=new Rect(106f/1254f,117f/1254f,1042f/1254f,1020f/1254f);return;}
  if(raritySlotConfig==null){var config=GameResources.Load<TextAsset>("Mobile/UI/Inventory/Rarity/RaritySlotConfig");if(config)raritySlotConfig=JsonUtility.FromJson<RaritySlotConfig>(config.text);}
  if(raritySlotConfig?.tierToRarity==null||tier>raritySlotConfig.tierToRarity.Length)return;
  int index=Mathf.Clamp(raritySlotConfig.tierToRarity[tier-1],0,6);if(!raritySlotTextures[index])raritySlotTextures[index]=GameResources.Load<Texture2D>("Mobile/UI/Inventory/Rarity/InventorySlot-"+raritySlotNames[index]);if(raritySlotTextures[index])image.texture=raritySlotTextures[index];
 }
}
