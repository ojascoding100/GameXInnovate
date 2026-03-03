using Unity.Netcode.Components;
using UnityEngine;

[DisallowMultipleComponent]
public class ClientNetworkTransform : NetworkTransform
{
    // This determines if the client can write to the transform
    protected override bool OnIsServerAuthoritative()
    {
        return false;
    }
}