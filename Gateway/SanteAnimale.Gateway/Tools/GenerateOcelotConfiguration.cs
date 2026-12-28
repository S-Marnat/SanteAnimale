using System.Text.Json;

namespace SanteAnimale.Gateway.Tools
{
    public static class GenerateOcelotConfiguration
    {
        public static void Generate(string repertoireRacine)
        {
            // Dossier contenant les fichiers de configuration
            var configurationFolder = Path.Combine(repertoireRacine, "Configuration");

            // Liste des routes à inclure dans le fichier final
            var routes = new List<JsonElement>();

            // Liste des fichiers de routes à inclure
            string[] routeFiles =
            [
                "ocelot.auth.json"
            ];

            // Parcours de chaque fichier de routes et ajout des routes au fichier final
            foreach (var file in routeFiles)
            {
                // Construction du chemin complet vers le fichier de routes
                var path = Path.Combine(configurationFolder, file);

                // Vérification de l'existence du fichier
                if (!File.Exists(path))
                    continue;

                // Lecture et récupération du contenu du fichier de routes
                var json = File.ReadAllText(path);

                // Désérialisation du contenu JSON en une liste d'éléments JSON
                var fileRoutes = JsonSerializer.Deserialize<List<JsonElement>>(json);

                // Si la désérialisation a réussi, ajout des routes du fichier à la liste finale
                if (fileRoutes is not null)
                    routes.AddRange(fileRoutes);
            }

            // Lecture du fichier de configuration globale puis analyse du contenu pour créer un document JSON
            var globalConfiguration = JsonDocument.Parse(
                File.ReadAllText(
                    Path.Combine(configurationFolder, "ocelot.global.json")));

            // Création de l'objet final contenant les routes et la configuration globale
            var finalConfiguration = new
            {
                // Ajout des routes collectées
                Routes = routes,

                // Ajout de la configuration globale extraite du fichier
                GlobalConfiguration = globalConfiguration.RootElement.GetProperty("GlobalConfiguration")
            };

            // Sérialisation de l'objet final en JSON avec indentation pour une meilleure lisibilité
            var result = JsonSerializer.Serialize(
                finalConfiguration,
                new JsonSerializerOptions
                {
                    WriteIndented = true
                });

            // Écriture du résultat dans le fichier ocelot.json
            File.WriteAllText(Path.Combine(repertoireRacine, "ocelot.json"), result);

            Console.WriteLine("Fichier ocelot.json généré.");
        }
    }
}