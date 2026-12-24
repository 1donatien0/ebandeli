using Ebandeli.Services;

namespace Ebandeli.Tests;

// Chaque test prend un nom de verrou unique : un vrai Ebandeli ouvert n'est jamais concerné.
public class SingleInstanceTests
{
    [Fact]
    public void La_premiere_instance_obtient_le_verrou()
    {
        using var first = SingleInstance.Acquire(UniqueName());

        Assert.True(first.IsFirst);
    }

    [Fact]
    public void Une_seconde_instance_est_refusee()
    {
        var name = UniqueName();
        using var first = SingleInstance.Acquire(name);

        // Un verrou se prend par fil : la seconde instance vient d'un autre fil, comme d'un autre processus.
        var secondIsFirst = OnOtherThread(() =>
        {
            using var second = SingleInstance.Acquire(name);
            return second.IsFirst;
        });

        Assert.False(secondIsFirst);
    }

    [Fact]
    public void Le_second_lancement_previent_la_premiere_instance()
    {
        var name = UniqueName();
        using var first = SingleInstance.Acquire(name);
        using var shown = new ManualResetEventSlim();
        first.Listen(shown.Set);

        OnOtherThread(() =>
        {
            using var second = SingleInstance.Acquire(name);
            return second.IsFirst;
        });

        Assert.True(shown.Wait(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public void Apres_la_fermeture_le_verrou_est_de_nouveau_libre()
    {
        var name = UniqueName();
        SingleInstance.Acquire(name).Dispose();

        var again = OnOtherThread(() =>
        {
            using var next = SingleInstance.Acquire(name);
            return next.IsFirst;
        });

        Assert.True(again);
    }

    [Fact]
    public void Un_verrou_abandonne_par_une_instance_tombee_est_repris()
    {
        var name = UniqueName();
        // Une instance qui s'arrête brutalement : son fil se termine sans libérer le verrou.
        var crashed = new Thread(() => SingleInstance.Acquire(name));
        crashed.Start();
        crashed.Join();

        var recovered = OnOtherThread(() =>
        {
            using var next = SingleInstance.Acquire(name);
            return next.IsFirst;
        });

        Assert.True(recovered);
    }

    [Fact]
    public void Fermer_deux_fois_ne_pose_pas_de_probleme()
    {
        var instance = SingleInstance.Acquire(UniqueName());

        instance.Dispose();
        instance.Dispose();
    }

    private static string UniqueName() => @"Local\ebandeli.Tests." + Guid.NewGuid().ToString("N");

    private static T OnOtherThread<T>(Func<T> action)
    {
        T result = default!;
        var thread = new Thread(() => result = action());
        thread.Start();
        thread.Join();
        return result;
    }
}
