namespace FulboUY.Application.Privacy;

/// <summary>The privacy notice that people accept before their data is stored.</summary>
public static class PrivacyNotice
{
    /// <summary>Change it together with <c>client/src/privacy.js</c> every time the text of the notice changes.</summary>
    public const string CurrentVersion = "2026-12-30";

    public static void EnsureAccepted(string? version)
    {
        if (string.IsNullOrEmpty(version))
            throw new ArgumentException("Para seguir, leé y aceptá el aviso de privacidad.");
        if (version != CurrentVersion)
            throw new ArgumentException("El aviso de privacidad cambió. Recargá la página para leerlo y aceptarlo.");
    }
}
