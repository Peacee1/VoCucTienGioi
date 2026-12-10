using System;

using System.Collections;

using UnityEngine;

using UnityEngine.UI;



public sealed class CultivationQuizPortrait : MonoBehaviour

{

    public Image Initialize(Image portrait, DiscipleState state)

    {

        float size = portrait.rectTransform.sizeDelta.x;

        CultivationArtifactSelection.Ensure(state);

        CultivationArtifacts.Load();

        if (state.wingId > 0)

        {

            var wing = ArenaGear(portrait.transform, MobileDownloadArt.Load<Sprite>("Mobile/Characters/Wings/Wing" + state.wingId),

                Vector2.up * size * .12f, size * 1.45f);

            StartCoroutine(FlapArenaWing(wing.rectTransform));

        }

        var body = ArenaGear(portrait.transform, portrait.sprite, Vector2.zero, size);

        body.color = Color.white;

        portrait.color = Color.clear;

        string[] files = { "ThanhLong", "BachHo", "ChuTuoc", "HuyenVu", "NgocKyLan", "CuuViHo", "LoiUng", "HuyetGiao-v4", "HuKhongKinh", "HuyenGiapHat", "BachNguyetLoc", "LuuSaSu", "ThanhNhamTuong", "HuyenQuangDiep", "XichNhaTru", "LamDamThiem", "NguyetGiacLoc", "TinhViHo", "ThienHaDieu", "ThucNhatLang" };

        for (int slot = 0; slot < 4; slot++)

        {

            if (state.EquippedMountStars(slot) == 0) continue;

            int index = state.mountSet * 4 + slot;

            if (index < 0 || index >= files.Length) continue;

            ArenaGear(portrait.transform, MobileDownloadArt.Load<Sprite>("Shared/Cultivation/Mounts/" + files[index]),

                new Vector2(slot % 2 == 0 ? -.65f : .65f, slot < 2 ? .38f : -.35f) * size, size * .6f);

        }

        if (state.realm >= DiscipleState.HeavenlyRealm && state.relicStyles != null)

            for (int i = 0; i < Math.Min(4, state.relicStyles.Length); i++)

            {

                var relic = ArenaGear(portrait.transform, CultivationArtifacts.Relic(state.relicStyles[i]),

                    new Vector2(Mathf.Cos(i * Mathf.PI / 2), Mathf.Sin(i * Mathf.PI / 2)) * size * .7f,

                    size * .3f);

                StartCoroutine(RotateArenaGear(relic.rectTransform, 35));

            }

        return body;

    }



    private static Image ArenaGear(Transform parent, Sprite sprite, Vector2 point, float size)

    {

        var image = MakeBox("Trang bị đố vui", parent, point, Vector2.one * size).gameObject.AddComponent<Image>();

        image.sprite = sprite;

        image.preserveAspect = true;

        image.enabled = sprite != null;

        image.raycastTarget = false;

        return image;

    }





    private IEnumerator RotateArenaGear(RectTransform gear,float speed)

    {

        while(gear!=null){gear.Rotate(0,0,speed*Time.unscaledDeltaTime);yield return null;}

    }

    private IEnumerator FlapArenaWing(RectTransform wing)

    {

        while(wing!=null)

        {

            wing.localScale=new Vector3(1+Mathf.Sin(Time.unscaledTime*4)*.1f,1,1);

            yield return null;

        }

    }

    private static RectTransform MakeBox(string name,Transform parent,Vector2 point,Vector2 size)

    {

        var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();

        rect.SetParent(parent,false);rect.anchoredPosition=point;rect.sizeDelta=size;return rect;

    }

}

