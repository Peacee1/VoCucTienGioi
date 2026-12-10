using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(BoxCollider),typeof(SpriteRenderer))]
public sealed class GardenBedTouch : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] GardenSpecimen specimen;
    public int Slot { get; set; }
    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        GetComponentInParent<MobileHerbGarden>().SelectBed(Slot);
    }
}