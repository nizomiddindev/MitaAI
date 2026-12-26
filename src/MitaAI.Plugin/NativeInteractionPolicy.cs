namespace MitaAI.Plugin;

// PlayerMove.objectCastInteractive only says what is under the crosshair. It is also set for
// Mita's plain body and for camera-zoom helpers, where MiSide has nothing to activate.
internal static class NativeInteractionPolicy
{
    // Unknown objects still win over MitaAI, so native E interactions keep priority.
    internal static bool Blocks(bool hasObject, bool hasAction, bool isMitaBody, bool isZoomHelper)
        => hasObject && (hasAction || !(isMitaBody || isZoomHelper));
}
