using System;
using Newtonsoft.Json;
using UnityEngine;

namespace Movo.Data
{
    public class FirebaseConfig
    {
        public string ProjectId { get; set; }
        public string ApiKey { get; set; }

        // Loads Assets/MOVO/Resources/firebase-config.json (not in Git)
        public static FirebaseConfig Load()
        {
            TextAsset file = Resources.Load<TextAsset>("firebase-config");
            if (file == null)
                throw new InvalidOperationException(
                    "firebase-config.json is missing. Copy firebase-config.example.json, rename it, and add the API key.");
            return JsonConvert.DeserializeObject<FirebaseConfig>(file.text);
        }
    }
}