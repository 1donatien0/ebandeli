#if STORE
using Windows.ApplicationModel;
#endif

namespace Ebandeli.Services;

// Le lancement avec Windows, dans la version du Microsoft Store : un raccourci du dossier Démarrage y reste sans effet.
internal static class StoreStartup
{
    // Le même nom figure dans installer/store/AppxManifest.xml.
    internal const string TaskId = "EbandeliStartup";

#if STORE
    // Windows a le dernier mot : l'utilisateur peut aussi couper ce lancement dans le Gestionnaire des tâches.
    public static bool IsEnabled() => Wait(async () => (await StartupTask.GetAsync(TaskId)).State)
        is StartupTaskState.Enabled or StartupTaskState.EnabledByPolicy;

    public static void Set(bool enabled)
    {
        var state = Wait(async () =>
        {
            var task = await StartupTask.GetAsync(TaskId);
            if (enabled)
                return await task.RequestEnableAsync();
            task.Disable();
            return task.State;
        });
        var active = state is StartupTaskState.Enabled or StartupTaskState.EnabledByPolicy;
        if (active != enabled)
            throw new InvalidOperationException("À changer dans Paramètres, Applications, Démarrage.");
    }

    // Attendu hors du fil de l'interface, pour ne pas la bloquer sur elle-même.
    private static T Wait<T>(Func<Task<T>> action) => Task.Run(action).GetAwaiter().GetResult();
#endif
}
