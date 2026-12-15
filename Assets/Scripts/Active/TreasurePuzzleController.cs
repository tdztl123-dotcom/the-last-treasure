using System.Collections.Generic;
using UnityEngine;

public class TreasurePuzzleController : MonoBehaviour
{
    [SerializeField] private GameObject gate;
    [SerializeField] private int[] correctOrder = { 2, 1, 3 };

    private readonly List<PuzzleGem> litGems = new List<PuzzleGem>();
    private int nextIndex;
    private bool solved;

    public bool IsSolved => solved;
    internal bool CanSelectGems { get; set; } = true;
    public Transform Gate => gate.transform;
    public int MatchedCount => nextIndex;
    public int GemCount => correctOrder.Length;
    public string SequenceHint => string.Join(" → ", correctOrder);
    public void ha_selectGem(PuzzleGem gem)
    {
        if (!CanSelectGems || solved || gem == null || correctOrder.Length == 0)
            return;

        if (gate == null)
        {
            Debug.LogError("Hãy gán Treasury gate cho bộ giải đố.", this);
            return;
        }

        if (gem.gemNumber != correctOrder[nextIndex])
        {
            foreach (PuzzleGem litGem in litGems)
            {
                if (litGem != null)
                    litGem.ha_setGlow(false);
            }

            gem.FlashWrongSelection();
            HarborAudio.PlayAt(HarborAudio.Cue.Wrong, gem.transform);
            litGems.Clear();
            nextIndex = 0;
            return;
        }

        gem.ha_setGlow(true);
        HarborAudio.PlayAt(HarborAudio.Cue.Gem, gem.transform, .8f);
        litGems.Add(gem);
        nextIndex++;

        if (nextIndex == correctOrder.Length)
        {
            solved = true;
            HarborAudio.PlayAt(HarborAudio.Cue.Gate, gem.transform, .80f);
            gate.SetActive(false);
        }
    }
}
