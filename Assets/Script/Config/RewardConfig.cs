using UnityEngine;

[CreateAssetMenu(menuName = "Perfume/Reward Config", fileName = "Reward")]
public sealed class RewardConfig : ScriptableObject
{
    [SerializeField] private string rewardName;
    [SerializeField] private Sprite icon;
    [SerializeField] private Sprite nameSprite;

    internal string RewardName => rewardName;
    internal Sprite Icon => icon;
    internal Sprite NameSprite => nameSprite;
}
