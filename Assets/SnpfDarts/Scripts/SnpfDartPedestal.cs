using UdonSharp;
using UnityEngine;

// Three hand darts on the pedestal. Visible while a game is running; only the current thrower can pick them up.
[UdonBehaviourSyncMode(BehaviourSyncMode.NoVariableSync)]
public class SnpfDartPedestal : UdonSharpBehaviour
{
    public SnpfDartPickup[] darts;

    public void Apply(bool playing, bool turnOver, bool mine, int usedMask, int visualPacked)
    {
        for (int i = 0; i < darts.Length; i++)
        {
            bool used = ((usedMask >> i) & 1) != 0;
            bool visible = playing && !turnOver && !used;
            darts[i].visual.Apply(visualPacked);
            darts[i].SetState(visible, visible && mine);
        }
    }

    public void ClaimAndReset()
    {
        for (int i = 0; i < darts.Length; i++) darts[i].ResetToSlot();
    }

    public void ForceDropAll()
    {
        for (int i = 0; i < darts.Length; i++) darts[i].ForceDrop();
    }
}
