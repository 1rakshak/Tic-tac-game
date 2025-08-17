using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class TileClickUI : MonoBehaviour, IPointerClickHandler
{
    [HideInInspector] public int tileIndex = -1;
    Image backgroundImage;
    Image symbolImage;
    bool isClicked = false;

    // Store original background so ResetTile can restore it
    Sprite originalBackgroundSprite = null;
    Color originalBackgroundColor = Color.white;

    void Awake()
    {
        backgroundImage = GetComponent<Image>();
        if (backgroundImage != null)
        {
            originalBackgroundSprite = backgroundImage.sprite;
            originalBackgroundColor = backgroundImage.color;
        }

        Transform sym = transform.Find("Symbol");
        if (sym != null) symbolImage = sym.GetComponent<Image>();
        if (symbolImage == null)
        {
            Debug.LogWarning(name + " : Symbol child Image not found. Create a child named 'Symbol' with an Image component.");
        }

        // Start clean
        if (symbolImage != null) symbolImage.sprite = null;
        if (backgroundImage != null) backgroundImage.color = originalBackgroundColor;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        TryHandleClick();
    }

    void TryHandleClick()
    {
        if (isClicked) return;
        if (GameManagerUI.instance == null) return;
        if (GameManagerUI.instance.gameOver) return;

        bool accepted = GameManagerUI.instance.HandleTileClick(tileIndex, symbolImage, backgroundImage);
        if (accepted) isClicked = true;
    }

    public void ResetTile()
    {
        isClicked = false;
        if (symbolImage != null) symbolImage.sprite = null;
        if (backgroundImage != null)
        {
            backgroundImage.sprite = originalBackgroundSprite;
            backgroundImage.color = originalBackgroundColor;
        }
    }

    // Helper for debug: returns whether symbol currently set (not empty)
    public bool HasSymbol()
    {
        return (symbolImage != null && symbolImage.sprite != null) ||
               (backgroundImage != null && backgroundImage.sprite != originalBackgroundSprite && backgroundImage.sprite != null);
    }
}