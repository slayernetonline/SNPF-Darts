using UdonSharp;
using UnityEngine;

// Generic UI button target: forwards its id to the panel (Button.onClick -> UdonBehaviour.SendCustomEvent("OnClick")).
[UdonBehaviourSyncMode(BehaviourSyncMode.NoVariableSync)]
public class SnpfUiRelay : UdonSharpBehaviour
{
    public SnpfDartsPanel panel;
    public int id;

    public void OnClick()
    {
        panel.OnButton(id);
    }
}
