using UnityEngine;

namespace PirateSurvival
{
    [CreateAssetMenu(menuName="Pirate Survival/Settings")]
    public class IslandConfig : ScriptableObject
    {
        public float walkSpeed=3.4f, sprintSpeed=5.8f, swimSpeed=2.8f, acceleration=14;
        public float maxHealth=100, maxStamina=100, gravity=22, jumpHeight=1.1f;
        public int inventorySlots=24, targetFrameRate=60;
        public float maxWeight=35, enemyWakeDistance=65;
        public Sprite journalArt;
        public Material effectMaterial;
    }
}
