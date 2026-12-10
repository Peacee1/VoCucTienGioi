using System.Collections.Generic;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.U2D;
using UnityEngine.U2D.Animation;

internal static class GhostBoatSkinInstaller
{
    private const string Folder = "Assets/Resources/ToaKy/Sprites/LichLuyen/";
    private const int Joints = 5;
    private static readonly Vector2[] TasselPivots = {new(.172f,.36f), new(.5f,.16f), new(.828f,.36f)};
    private static readonly float[] PivotX = { .295f, .248f, .200f, .151f, .103f };
    private static readonly float[] PivotY = { .766f, .834f, .870f, .844f, .792f };

    [MenuItem("Tools/Tu Tien/Install Ghost Boat Skin")]
    public static void Install()
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(Folder + "ThuyenMa-LienDai.png");
        var factories = new SpriteDataProviderFactories();
        factories.Init();
        var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        var rect = provider.GetSpriteRects()[0];
        var size = rect.rect.size;
        var bones = new List<SpriteBone>();
        bones.Add(Bone("Boat Body", -1, Vector2.Scale(size, rect.pivot)));
        for (int side = 0; side < 2; side++)
        {
            Vector2 previous = bones[0].position;
            for (int j = 0; j < Joints; j++)
            {
                Vector2 point = Vector2.Scale(size, new Vector2(side == 0 ? PivotX[j] : 1-PivotX[j], PivotY[j]));
                bones.Add(Bone("Ribbon " + (side == 0 ? "Left " : "Right ") + (j+1),
                    j == 0 ? 0 : bones.Count-1, point-previous));
                previous = point;
            }
        }

        for(int i=0;i<TasselPivots.Length;i++)
            bones.Add(Bone("Tassel "+(i+1),0,Vector2.Scale(size,TasselPivots[i])-(Vector2)bones[0].position));
        const int columns = 96, rows = 56;
        var vertices = new Vertex2DMetaData[(columns+1)*(rows+1)];
        var triangles = new List<int>(columns*rows*6);
        var edges = new List<Vector2Int>();
        for (int y = 0; y <= rows; y++)
        for (int x = 0; x <= columns; x++)
        {
            int i = y*(columns+1)+x;
            var uv = new Vector2((float)x/columns,(float)y/rows);
            vertices[i] = new Vertex2DMetaData {position=Vector2.Scale(uv,size),boneWeight=Weight(uv)};
            if (x<columns && y<rows)
            {
                int top = i+columns+1;
                triangles.AddRange(new[]{i,top,i+1,i+1,top,top+1});
            }
            if (x<columns && (y==0 || y==rows)) edges.Add(new Vector2Int(i,i+1));
            if (y<rows && (x==0 || x==columns)) edges.Add(new Vector2Int(i,i+columns+1));
        }
        provider.GetDataProvider<ISpriteBoneDataProvider>().SetBones(rect.spriteID,bones);
        var data = provider.GetDataProvider<ISpriteMeshDataProvider>();
        data.SetVertices(rect.spriteID,vertices);
        data.SetIndices(rect.spriteID,triangles.ToArray());
        data.SetEdges(rect.spriteID,edges.ToArray());
        provider.Apply();
        importer.SaveAndReimport();

        string path = "Assets/Resources/ToaKy/Prefabs/LichLuyen/GhostBoat.prefab";
        var prefab = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var visual = prefab.GetComponent<GhostBoatVisual>();
            var renderer = prefab.GetComponent<SpriteRenderer>();
            renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Folder+"ThuyenMa-LienDai.png");
            var body = prefab.transform.Find("Boat Body");
            if (!body) { body = new GameObject("Boat Body").transform; body.SetParent(prefab.transform,false); }
            var transforms = new Transform[bones.Count];
            transforms[0] = body;
            var visualData = new SerializedObject(visual);
            var ribbons = visualData.FindProperty("ribbonBones");
            for (int i=1;i<=Joints*2;i++)
            {
                var joint = (Transform)ribbons.GetArrayElementAtIndex(i-1).objectReferenceValue;
                joint.SetParent(transforms[bones[i].parentId],false);
                joint.localPosition = bones[i].position * (renderer.sprite.bounds.size.x/size.x);
                joint.localRotation = Quaternion.identity;
                transforms[i]=joint;
            }
            var tassels = visualData.FindProperty("tasselBones");
            tassels.arraySize=TasselPivots.Length;
            for(int i=0;i<TasselPivots.Length;i++)
            {
                int index=1+Joints*2+i;
                var joint=body.Find(bones[index].name);
                if(!joint){joint=new GameObject(bones[index].name).transform; joint.SetParent(body,false);}
                joint.localPosition=bones[index].position*(renderer.sprite.bounds.size.x/size.x);
                joint.localRotation=Quaternion.identity;
                transforms[index]=joint;
                tassels.GetArrayElementAtIndex(i).objectReferenceValue=joint;
            }
            visualData.ApplyModifiedPropertiesWithoutUndo();
            var skin = prefab.GetComponent<SpriteSkin>() ?? prefab.AddComponent<SpriteSkin>();
            skin.alwaysUpdate=true;
            skin.forceCpuDeformation=true;
            skin.SetRootBone(body);
            skin.SetBoneTransforms(transforms);
            var old = prefab.GetComponent<RawImage>();
            var material=old.material;
            var texture=old.texture;
            if (!(old is GhostBoatSkinImage)) Object.DestroyImmediate(old);
            var image=prefab.GetComponent<GhostBoatSkinImage>() ?? prefab.AddComponent<GhostBoatSkinImage>();
            image.material=material;
            image.texture=texture;
            image.raycastTarget=false;
            image.enabled=false;
            var imageData=new SerializedObject(image);
            imageData.FindProperty("source").objectReferenceValue=renderer;
            imageData.FindProperty("skin").objectReferenceValue=skin;
            imageData.ApplyModifiedPropertiesWithoutUndo();
            visualData.Update();
            visualData.FindProperty("boatPortrait").objectReferenceValue=image;
            visualData.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(prefab,path);
        }
        finally { PrefabUtility.UnloadPrefabContents(prefab); }
    }

    private static SpriteBone Bone(string name,int parent,Vector2 position) =>
        new SpriteBone { name=name, parentId=parent, position=position, rotation=Quaternion.identity, length=60 };

    private static BoneWeight Weight(Vector2 uv)
    {
        for(int i=0;i<TasselPivots.Length;i++)
        {
            Vector2 pivot=TasselPivots[i];
            float depth=pivot.y-uv.y;
            float width=i==1?.033f:.026f;
            if(depth<=0 || Mathf.Abs(uv.x-pivot.x)>=width)continue;
            float side=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(width*.7f,width,Mathf.Abs(uv.x-pivot.x)));
            float blendWeight=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.025f,depth))*side;
            return new BoneWeight {boneIndex0=0,weight0=1-blendWeight,
                boneIndex1=1+Joints*2+i,weight1=blendWeight};
        }
        bool right=uv.x>.5f;
        float x=Mathf.Min(uv.x,1-uv.x);
        float strength=(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.238f,.302f,x))) *
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(.707f,.775f,uv.y));
        float segment=Mathf.Clamp((.295f-x)/.048f,0,Joints-1);
        int first=Mathf.FloorToInt(segment);
        float blend=segment-first;
        int offset=1+(right?Joints:0);
        return new BoneWeight { boneIndex0=0,weight0=1-strength,
            boneIndex1=offset+first,weight1=strength*(1-blend),
            boneIndex2=offset+Mathf.Min(first+1,Joints-1),weight2=strength*blend };
    }
}
