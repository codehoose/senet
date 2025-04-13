using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class CannotMoveDialog : MonoBehaviour
{
    [SerializeField] private Sprite[] dancers;
    [SerializeField] private Image dancerImage;
    [SerializeField] private Button okButton;

    public UnityEvent onOkClicked;

    private void Start()
    {
        okButton.onClick.AddListener(() => onOkClicked?.Invoke());
    }

    public void SetDancer(int index)
    {
        index %= dancers.Length;
        dancerImage.sprite = dancers[index];
    }
}
