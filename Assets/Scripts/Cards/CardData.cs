using UnityEngine;

/// <summary>
/// Datos estáticos de una carta. Crear assets desde Create > Deckbuilder > Card Data.
/// </summary>
[CreateAssetMenu(fileName = "NewCard", menuName = "Deckbuilder/Card Data")]
public class CardData : ScriptableObject
{
    [Header("Identidad")]
    public string id;
    public string cardName;
    public CardRarity rarity = CardRarity.Common;

    [Tooltip("Peso en el pool de recompensas. 0 = usar el peso por defecto de la rareza.")]
    public float weightOverride;

    [Header("Presentación")]
    [Tooltip("Coste de energía para jugar la carta.")]
    public int energyCost;
    public Sprite cardImage;
    [TextArea(2, 4)]
    public string description;

    [Header("Valores de combate")]
    public int damageValue;
    public int blockValue;
}
