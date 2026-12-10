using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Bakes editable scene objects and mesh assets. Nothing is generated at runtime.
[InitializeOnLoad]
public static class MobileCourtyardGrassBuilder
{
    const string ScenePath="Assets/Scenes/Mobile/KhuTapDich.unity";
    const string Art="Assets/Resources/DongPhu/Meshes/";
    const string Pending="Library/MobileCourtyardGrass.pending";
    const string RootName="Co manhua - Gio lay";

    static MobileCourtyardGrassBuilder()
    {
        if(File.Exists(Pending))MobileEditorMigrations.Register(RunPending);
    }

    static void RunPending()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating)
        {MobileEditorMigrations.Register(RunPending);return;}
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        try{Bake();File.Delete(Pending);}
        catch(Exception error){Debug.LogException(error);}
    }

    [MenuItem("Tools/Mobile Courtyard/Bake Wind Grass")]
    public static void Bake()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play before baking courtyard grass.");
        if(EditorSceneManager.GetActiveScene().isDirty)
            throw new InvalidOperationException("Save the current scene before baking courtyard grass.");
        const string windPath="Assets/Resources/DongPhu/Materials/CourtyardGrassWind.mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(windPath);
        if (!material && !File.Exists(windPath))
        {
            var wind=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/DongPhu/Shaders/CourtyardGrassWind.shader");
            var tuft=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/DongPhu/Sprites/GrassTuft.png");
            if (wind && tuft)
            {
                material=new Material(wind) { mainTexture=tuft };
                AssetDatabase.CreateAsset(material,windPath);
            }
        }
        var groundMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/DongPhu/Materials/CourtyardGround.mat");
        if(!material||!material.mainTexture||!groundMaterial)
            throw new InvalidOperationException("Courtyard grass assets are not imported yet.");
        var scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
        foreach(var root in scene.GetRootGameObjects())
        {
            if(root.name==RootName)UnityEngine.Object.DestroyImmediate(root);
            else if(root.name.StartsWith("Mat san",StringComparison.Ordinal))
            {root.name="Mat san - Co manhua";root.GetComponent<MeshRenderer>().sharedMaterial=groundMaterial;}
        }
        var parent=new GameObject(RootName);
        if(!AssetDatabase.IsValidFolder(Art+"GrassMeshes"))
            AssetDatabase.CreateFolder(Art.TrimEnd('/'),"GrassMeshes");
        var rng=new System.Random(947321);
        const int rows=71, columns=71, bandRows=15, segments=5;
        const float spacing=.88f;
        Vector3 up=Quaternion.Euler(35,0,0)*Vector3.up;
        int patchCount=0,vertexCount=0,chunkCount=0;
        for(int firstRow=0;firstRow<rows;firstRow+=bandRows)
        {
            var vertices=new List<Vector3>();var uv=new List<Vector2>();
            var roots=new List<Vector4>();var colors=new List<Color>();var indices=new List<int>();
            // Far rows first for transparent blade overlap from the saved camera.
            for(int row=Math.Min(rows,firstRow+bandRows)-1;row>=firstRow;row--)
            for(int col=0;col<columns;col++)
            {
                float x=(col-(columns-1)*.5f)*spacing+Range(rng,-.3f,.3f);
                float z=(row-(rows-1)*.5f)*spacing+Range(rng,-.3f,.3f);
                float height=Range(rng,.32f,.58f),width=height*Range(rng,1.0f,1.3f);
                float phase=Range(rng,0,Mathf.PI*2);
                Color tint=Color.Lerp(new Color(.72f,.86f,.73f),Color.white,Range(rng,.25f,.8f));
                int start=vertices.Count;bool flip=rng.Next(2)==0;
                for(int strip=0;strip<=segments;strip++)
                {
                    float t=strip/(float)segments;
                    for(int side=0;side<2;side++)
                    {
                        vertices.Add(new Vector3(x,.025f,z)+up*(t*height)+Vector3.right*((side-.5f)*width));
                        uv.Add(new Vector2(flip?1-side:side,t));
                        roots.Add(new Vector4(x,z,phase,0));colors.Add(tint);
                    }
                    if(strip<segments)
                    {
                        int a=start+strip*2;
                        indices.Add(a);indices.Add(a+2);indices.Add(a+1);
                        indices.Add(a+1);indices.Add(a+2);indices.Add(a+3);
                    }
                }
                patchCount++;
            }
            var mesh=new Mesh{name="Courtyard grass band "+chunkCount};
            mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetUVs(1,roots);mesh.SetColors(colors);
            mesh.SetTriangles(indices,0);mesh.RecalculateBounds();
            var bounds=mesh.bounds;bounds.Expand(new Vector3(.4f,.1f,.4f));mesh.bounds=bounds;
            string path=Art+"GrassMeshes/GrassBand"+chunkCount.ToString("00")+".asset";
            var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(saved){EditorUtility.CopySerialized(mesh,saved);UnityEngine.Object.DestroyImmediate(mesh);}
            else{AssetDatabase.CreateAsset(mesh,path);saved=mesh;}
            var band=new GameObject("Co gio - Dai "+chunkCount,typeof(MeshFilter),typeof(MeshRenderer));
            band.transform.SetParent(parent.transform,false);band.GetComponent<MeshFilter>().sharedMesh=saved;
            var renderer=band.GetComponent<MeshRenderer>();renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            renderer.lightProbeUsage=LightProbeUsage.Off;renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            renderer.sortingOrder=-900+chunkCount;
            vertexCount+=vertices.Count;chunkCount++;
        }
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        string report="{\"patches\":"+patchCount+",\"meshChunks\":"+chunkCount+",\"vertices\":"+vertexCount+",\"scene\":\""+ScenePath+"\"}";
        File.WriteAllText("Library/MobileCourtyardGrass-report.json",report);
        Debug.Log("COURTYARD_GRASS_BAKED "+report);
    }

    static float Range(System.Random random,float min,float max)=>(float)(min+random.NextDouble()*(max-min));
}
