using UnityEngine;

public class BoardIcon : MonoBehaviour
{
    private SpriteRenderer spriteRenderer;

    [SerializeField] private Sprite[] sprites;

    public enum BoardIconType
    {
        One,
        Two,
        Three,
        HouseOfBeauty,
        Waves,
        Ankh
    }

    private void Awake()
    {
        spriteRenderer = transform.GetComponentInChildren<SpriteRenderer>();
    }

    public void SetIcon(BoardIconType iconType)
    {
        var index = (int)iconType;
        spriteRenderer.sprite = sprites[index];
    }
}
