using UnityEngine;

/// <summary>
/// Datos estáticos de un enemigo. Crear assets desde Create > Deckbuilder > Enemy Data.
/// </summary>
[CreateAssetMenu(fileName = "NewEnemy", menuName = "Deckbuilder/Enemy Data")]
public class EnemyData : ScriptableObject
{
    public string id;
    public string displayName = "Enemy";
    public int maxHp = 40;
    public int attackDamage = 6;
    public int defendBlock = 5;
}
