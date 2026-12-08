using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using OblizionOrganizer.Models;

namespace OblizionOrganizer.Services
{
    public class ConfigService
    {
        private readonly string _configPath;
        private static readonly JsonSerializerOptions _jsonOptions = new()
        {
            WriteIndented = true
        };

        public ConfigService()
        {
            string appDataDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "OblizionOrganizer");

            Directory.CreateDirectory(appDataDir);
            _configPath = Path.Combine(appDataDir, "config.json");
        }

        public AppConfig Load()
        {
            if (!File.Exists(_configPath))
            {
                var defaultConfig = CreateDefaultConfig();
                Save(defaultConfig);
                return defaultConfig;
            }

            try
            {
                string json = File.ReadAllText(_configPath);
                var config = JsonSerializer.Deserialize<AppConfig>(json);

                if (config == null || config.Rules.Count == 0)
                    return CreateDefaultConfig();

                return config;
            }
            catch
            {
                
                return CreateDefaultConfig();
            }
        }

        public void Save(AppConfig config)
        {
            string json = JsonSerializer.Serialize(config, _jsonOptions);
            File.WriteAllText(_configPath, json);
        }

        private static AppConfig CreateDefaultConfig() => new()
        {
            TargetFolder = string.Empty,
            AutoWatchEnabled = false,
            Rules = new List<SortRule>
            {
                new() { Name = "Images", Extensions = [".jpg", ".jpeg", ".png", ".webp", ".bmp"], TargetSubfolder = "Images" },
                new() { Name = "Documents", Extensions = [".pdf", ".txt", ".docx", ".xlsx"], TargetSubfolder = "Documents" },
                new() { Name = "Archives", Extensions = [".zip", ".rar", ".7z"], TargetSubfolder = "Archives" }
            }
        };
    }
}
