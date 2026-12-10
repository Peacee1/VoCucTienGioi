using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed partial class MobileHerbGarden : MonoBehaviour
{
    public const string ScenePath = "Assets/Scenes/Mobile/VuonLinhThuc.unity";
    internal static bool ReturnToSectGarden { get; set; }

    [SerializeField] Camera gardenCamera;
    [SerializeField] SpriteRenderer ground;
    [SerializeField] GardenSpecimen[] plants;
    [SerializeField] SpriteRenderer[] beds;
    [SerializeField] Text plantName;
    [SerializeField] Text seedName;
    [SerializeField] Image seedIcon;
    [SerializeField] Button back;
    int lastWidth, lastHeight;
    bool leaving;

    static readonly Vector2[] Centers = {
        new Vector2(.265f,.69f), new Vector2(.735f,.69f),
        new Vector2(.265f,.47f), new Vector2(.735f,.47f),
        new Vector2(.265f,.25f), new Vector2(.735f,.25f)
    };

    void Start()
    {
        back.onClick.AddListener(Leave);
        OpenGarden();
        FitGarden();
    }

    void LateUpdate()
    {
        if (gardenCamera.pixelWidth != lastWidth || gardenCamera.pixelHeight != lastHeight) FitGarden();
    }

    public void FitGarden()
    {
        lastWidth = gardenCamera.pixelWidth;
        lastHeight = gardenCamera.pixelHeight;
        float height = 2 * gardenCamera.orthographicSize;
        float width = height * gardenCamera.aspect;
        var view = gardenCamera.transform;
        Vector2 artSize = ground.sprite.bounds.size;
        ground.transform.SetPositionAndRotation(gardenCamera.ViewportToWorldPoint(new Vector3(.5f,.5f,40)),view.rotation);
        ground.transform.localScale = Vector3.one * Mathf.Max(width / artSize.x, height / artSize.y);
        float bedWidth = Mathf.Min(width * .405f, height * .31f);

        for (int i = 0; i < beds.Length; i++)
        {
            Vector2 center = Centers[i];

            var bed = beds[i];
            Vector3 point = gardenCamera.ViewportToWorldPoint(new Vector3(center.x,center.y,14));
            bed.transform.SetPositionAndRotation(point + view.forward * 3, view.rotation);
            bed.transform.localScale = Vector3.one * (bedWidth / bed.sprite.bounds.size.x);
            var plant = plants[i];
            if (!plant) continue;
            var shape = plant.GetComponent<BoxCollider>().size;
            float scale = Mathf.Min(bedWidth * .79f / Mathf.Max(shape.x,shape.z),height * .15f / shape.y);
            plant.transform.SetPositionAndRotation(point,Quaternion.identity);
            plant.transform.localScale = Vector3.one * scale;
        }
    }

    public void Inspect(MobileItemDefinition seed)
    {
        seedIcon.enabled = seed != null;
        if (!seed)
        {
            plantName.text = "Luống trống";
            seedName.text = "Chưa có linh thực";
            return;
        }
        plantName.text = seed.displayName.StartsWith("Hạt ") ? seed.displayName.Substring(4) : seed.displayName;
        seedName.text = seed.displayName + "  ·  Bậc " + seed.tier;
        seedIcon.sprite = seed.sprite;
        seedIcon.preserveAspect = true;
    }

    void Leave()
    {
        if (leaving) return;
        leaving = true;
        ReturnToSectGarden = true;
        SceneManager.LoadSceneAsync(MobileServantArea.SceneName);
    }
}