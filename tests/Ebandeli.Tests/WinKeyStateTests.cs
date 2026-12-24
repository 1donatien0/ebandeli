using Ebandeli.Services;

namespace Ebandeli.Tests;

public class WinKeyStateTests
{
    [Fact]
    public void La_touche_windows_tapee_seule_ouvre_ebandeli()
    {
        var state = new WinKeyState();

        Assert.False(Down(state));
        Assert.True(Up(state));
    }

    [Fact]
    public void Win_et_une_autre_touche_garde_le_raccourci_de_windows()
    {
        var state = new WinKeyState();
        Down(state);

        Assert.False(state.OnKey(isWin: false, isUp: false, injected: false, modifiersDown: false));
        Assert.False(state.OnKey(isWin: false, isUp: true, injected: false, modifiersDown: false));
        Assert.False(Up(state));
    }

    [Fact]
    public void Un_modificateur_deja_enfonce_annule_l_ouverture()
    {
        var state = new WinKeyState();

        Assert.False(Down(state, modifiers: true));
        Assert.False(Up(state));
    }

    [Fact]
    public void Un_modificateur_enfonce_au_relachement_annule_l_ouverture()
    {
        var state = new WinKeyState();
        Down(state);

        Assert.False(Up(state, modifiers: true));
    }

    [Fact]
    public void La_repetition_automatique_ne_change_rien()
    {
        var state = new WinKeyState();
        Down(state);
        Down(state);
        Down(state, modifiers: true);

        Assert.True(Up(state));
    }

    [Fact]
    public void Les_evenements_injectes_sont_ignores()
    {
        var state = new WinKeyState();

        Assert.False(state.OnKey(isWin: true, isUp: false, injected: true, modifiersDown: false));
        Assert.False(state.OnKey(isWin: true, isUp: true, injected: true, modifiersDown: false));

        Down(state);
        state.OnKey(isWin: false, isUp: false, injected: true, modifiersDown: false);
        Assert.True(Up(state));
    }

    [Fact]
    public void Un_relachement_sans_appui_ne_fait_rien() =>
        Assert.False(Up(new WinKeyState()));

    [Fact]
    public void Chaque_frappe_repart_de_zero()
    {
        var state = new WinKeyState();
        Down(state);
        state.OnKey(isWin: false, isUp: false, injected: false, modifiersDown: false);
        Up(state);

        Down(state);
        Assert.True(Up(state));
    }

    [Fact]
    public void Remettre_a_zero_oublie_l_appui_en_cours()
    {
        var state = new WinKeyState();
        Down(state);

        state.Reset();

        Assert.False(Up(state));
    }

    private static bool Down(WinKeyState state, bool modifiers = false) =>
        state.OnKey(isWin: true, isUp: false, injected: false, modifiersDown: modifiers);

    private static bool Up(WinKeyState state, bool modifiers = false) =>
        state.OnKey(isWin: true, isUp: true, injected: false, modifiersDown: modifiers);
}
