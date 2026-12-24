namespace Ebandeli.Services;

// Reconnaît la touche Windows tapée seule : enfoncée puis relâchée sans autre touche ni modificateur.
// Win + E, Win + D ou Ctrl + Win gardent leur rôle habituel dans Windows.
internal sealed class WinKeyState
{
    private bool _down;
    private bool _used;

    // Renvoie vrai au relâchement d'une touche Windows tapée seule.
    // injected : un événement produit par un programme, comme le relâchement qu'Ebandeli réinjecte lui-même.
    public bool OnKey(bool isWin, bool isUp, bool injected, bool modifiersDown)
    {
        if (injected)
            return false;

        if (isWin)
        {
            if (!isUp)
            {
                // La répétition automatique renvoie des appuis : seul le premier compte.
                if (!_down)
                    _used = modifiersDown;
                _down = true;
                return false;
            }

            var tap = _down && !_used && !modifiersDown;
            Reset();
            return tap;
        }

        if (!isUp && _down)
            _used = true;
        return false;
    }

    public void Reset()
    {
        _down = false;
        _used = false;
    }
}
