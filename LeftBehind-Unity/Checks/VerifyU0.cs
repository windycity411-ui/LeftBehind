using UnityEngine;
using LeftBehind.Core;
public static class VerifyU0 {
 public static void Run(){
 var a=new SaveV1();
 a.inventory.bag=new[]{new ItemStack("RiceSeeds",50)};
 a.inventory.locker=new[]{new ItemStack("ScrapWood",1)};
 var b=JsonUtility.FromJson<SaveV1>(JsonUtility.ToJson(a));
 if(!ItemRules.Valid(b.inventory)||b.inventory.bag[0].count!=50||b.inventory.locker[0].itemId!="ScrapWood"||b.version!=1)throw new System.Exception("U0 failed");
 Debug.Log("U0 UNITY PASS "+Application.unityVersion);
 }
}
