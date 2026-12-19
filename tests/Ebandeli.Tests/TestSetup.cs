using System.Runtime.CompilerServices;
using Ebandeli.Helpers;

// Le journal est commun à tous les tests : ils s'exécutent l'un après l'autre.
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace Ebandeli.Tests;

internal static class TestSetup
{
    // Aucun test n'écrit dans le vrai journal de l'utilisateur.
    [ModuleInitializer]
    internal static void Initialize() => Log.Folder = null;
}
