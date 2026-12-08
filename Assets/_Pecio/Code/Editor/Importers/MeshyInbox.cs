// Pecio — la entrada de modelos de Meshy. Se deja el zip descargado (o sus archivos sueltos) en
// MeshyEntrada/<Carpeta>/ en la raíz del proyecto (fuera de Assets: los originales pesan decenas de megas y no se
// suben), con <Carpeta> = Boat, Diver, Treasures, Props, Creatures, Sites o Trees. Con el editor abierto, cada pocos segundos:
//   1. descomprime los zips;
//   2. por cada modelo, le pone un nombre corto (MeshyNames.Clean) y guarda los originales en MeshyEntrada/_Hechos/<Nombre>;
//   3. lanza Blender sin ventana (Tools/Meshy/meshy_prepare.py): reduce los triángulos, lo orienta, lo pone a escala,
//      coloca el origen y reduce las texturas, según la carpeta (MeshyNames.Presets);
//   4. deja el resultado en Assets/_Pecio/Art/Models/<Carpeta>/<Nombre>/ (<Nombre>.fbx, _Color.png, _Metal.png) y
//      PecioModelImporter le pone el material del juego. También deja una vista previa en _Hechos/<Nombre>.
// «Pecio › Meshy › Girar 180°» rehace el modelo seleccionado con el frente al revés (no se puede saber solo cuál es la
// proa). La ruta de Blender se busca sola o se elige en «Pecio › Meshy › Elegir Blender…».
using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Pecio.World.Logic;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Pecio.Editor.Importers
{
    [InitializeOnLoad]
    static class MeshyInbox
    {
        const string BlenderPref = "Pecio.Meshy.Blender";
        const string Done = "_Hechos";
        const string ModelsRoot = "Assets/_Pecio/Art/Models/";

        static readonly string ProjectRoot = Directory.GetParent(Application.dataPath).FullName;
        static string Inbox => Path.Combine(ProjectRoot, "MeshyEntrada");
        static string Script => Path.Combine(ProjectRoot, "Tools", "Meshy", "meshy_prepare.py");

        sealed class Job
        {
            public string Dest, Name, Raw;
            public int Turn;
            public Process Proc;
            public int ProgressId;
            public readonly System.Text.StringBuilder Log = new System.Text.StringBuilder();
        }

        static Job running;
        static double nextCheck;

        static MeshyInbox() { EditorApplication.update += Tick; }

        static void Tick()
        {
            if (EditorApplication.timeSinceStartup < nextCheck) return;
            nextCheck = EditorApplication.timeSinceStartup + 2;
            if (running != null) { if (running.Proc.HasExited) Finish(running); return; }
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            try { Scan(); }
            catch (Exception e) { Debug.LogError("[Pecio] Entrada de Meshy: " + e.Message); nextCheck += 30; }
        }

        static void Scan()
        {
            if (!Directory.Exists(Inbox))
            {
                foreach (var d in MeshyNames.Presets.Keys) Directory.CreateDirectory(Path.Combine(Inbox, d));
                return;
            }
            foreach (var dest in MeshyNames.Presets.Keys)
            {
                string dir = Path.Combine(Inbox, dest);
                if (!Directory.Exists(dir)) { Directory.CreateDirectory(dir); continue; }
                foreach (var zip in Directory.GetFiles(dir, "*.zip"))
                {
                    string to = Path.Combine(dir, Path.GetFileNameWithoutExtension(zip));
                    ZipFile.ExtractToDirectory(zip, to);
                    Directory.CreateDirectory(Path.Combine(Inbox, Done));
                    File.Move(zip, Unused(Path.Combine(Inbox, Done, Path.GetFileName(zip))));
                }
                var model = Directory.GetFiles(dir, "*.*", SearchOption.AllDirectories)
                    .FirstOrDefault(f => MeshyNames.RoleOf(f) == MeshyNames.Role.Model && Ready(f));
                if (model != null) { Take(dest, model); return; }
            }
        }

        /// <summary>Que el archivo no se esté copiando todavía (no ha cambiado en los últimos segundos).</summary>
        static bool Ready(string f) => (DateTime.Now - File.GetLastWriteTime(f)).TotalSeconds > 3;

        static string Unused(string path)
        {
            if (!File.Exists(path) && !Directory.Exists(path)) return path;
            for (int i = 2; ; i++)
            {
                string p = Path.Combine(Path.GetDirectoryName(path), Path.GetFileNameWithoutExtension(path) + i + Path.GetExtension(path));
                if (!File.Exists(p) && !Directory.Exists(p)) return p;
            }
        }

        /// <summary>Recoge un modelo y los archivos de su grupo, los guarda en _Hechos/<Nombre> y lo prepara.</summary>
        static void Take(string dest, string modelPath)
        {
            string dir = Path.GetDirectoryName(modelPath), stem = MeshyNames.Stem(modelPath);
            string name = MeshyNames.Unique(MeshyNames.Clean(stem),
                n => AssetDatabase.IsValidFolder(ModelsRoot + dest + "/" + n) || Directory.Exists(Path.Combine(Inbox, Done, n)));
            string raw = Path.Combine(Inbox, Done, name);
            Directory.CreateDirectory(raw);
            foreach (var f in Directory.GetFiles(dir).Where(f => MeshyNames.Stem(f) == stem))
                File.Move(f, Path.Combine(raw, Path.GetFileName(f)));
            // la carpeta que salió del zip, si se ha quedado vacía
            if (dir != Path.Combine(Inbox, dest) && !Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir);
            Start(dest, name, raw, 0);
        }

        static void Start(string dest, string name, string raw, int turn)
        {
            string blender = FindBlender();
            if (blender == null)
            {
                Debug.LogError("[Pecio] No encuentro Blender para preparar los modelos de Meshy: elígelo en «Pecio › Meshy › Elegir Blender…».");
                nextCheck = EditorApplication.timeSinceStartup + 60;
                return;
            }
            var files = Directory.GetFiles(raw);
            string fbx = files.First(f => MeshyNames.RoleOf(f) == MeshyNames.Role.Model);
            string color = files.FirstOrDefault(f => MeshyNames.RoleOf(f) == MeshyNames.Role.Color) ?? "-";
            string metal = files.FirstOrDefault(f => MeshyNames.RoleOf(f) == MeshyNames.Role.Metal) ?? "-";
            var p = MeshyNames.Presets[dest];
            string outDir = Path.Combine(ProjectRoot, ModelsRoot + dest, name);
            string inv(double d) => d.ToString(System.Globalization.CultureInfo.InvariantCulture);
            string args = $"-b --factory-startup -P \"{Script}\" -- \"{fbx}\" \"{color}\" \"{metal}\" \"{Path.Combine(outDir, name + ".fbx")}\" " +
                          $"{p.Tris} {inv(p.Size)} {p.Measure} {p.Base} {p.Texture} {turn} \"{Path.Combine(raw, name + "_vista.png")}\"";
            File.WriteAllText(Path.Combine(raw, "ajustes.txt"), $"{dest}\n{turn}\n");

            var job = new Job { Dest = dest, Name = name, Raw = raw, Turn = turn };
            job.Proc = new Process
            {
                StartInfo = new ProcessStartInfo(blender, args)
                {
                    UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
                },
            };
            job.Proc.OutputDataReceived += (_, e) => { if (e.Data != null) lock (job.Log) job.Log.AppendLine(e.Data); };
            job.Proc.ErrorDataReceived += (_, e) => { if (e.Data != null) lock (job.Log) job.Log.AppendLine(e.Data); };
            job.Proc.Start();
            job.Proc.BeginOutputReadLine();
            job.Proc.BeginErrorReadLine();
            job.ProgressId = Progress.Start($"Meshy: preparando {name}", $"{dest} · Blender reduce y ajusta el modelo", Progress.Options.Indefinite);
            running = job;
            Debug.Log($"[Pecio] Meshy: preparando «{name}» para {dest} con Blender…");
        }

        static void Finish(Job job)
        {
            running = null;
            Progress.Remove(job.ProgressId);
            string log;
            lock (job.Log) log = job.Log.ToString();
            string summary = log.Split('\n').FirstOrDefault(l => l.StartsWith("PECIO"))?.Trim();
            if (job.Proc.ExitCode != 0 || summary == null)
            {
                Debug.LogError($"[Pecio] Meshy: Blender no pudo preparar «{job.Name}». Los originales siguen en MeshyEntrada/{Done}/{job.Name}.\n{log}");
                return;
            }
            AssetDatabase.Refresh();
            Debug.Log($"[Pecio] Meshy: «{job.Name}» listo en {ModelsRoot}{job.Dest}/{job.Name} ({summary.Substring(6)}). " +
                      "Si el frente quedó al revés: «Pecio › Meshy › Girar 180°» con el modelo seleccionado.");
        }

        static string FindBlender()
        {
            string saved = EditorPrefs.GetString(BlenderPref, "");
            if (File.Exists(saved)) return saved;
            foreach (var drive in new[] { "C", "D", "E" })
            foreach (var pf in new[] { "Program Files", "Program Files (x86)" })
            {
                string root = $"{drive}:/{pf}/Blender Foundation";
                if (!Directory.Exists(root)) continue;
                var exe = Directory.GetDirectories(root).OrderByDescending(d => d)
                    .Select(d => Path.Combine(d, "blender.exe")).FirstOrDefault(File.Exists);
                if (exe != null) return exe;
            }
            return null;
        }

        [MenuItem("Pecio/Meshy/Abrir la carpeta de entrada")]
        static void OpenInbox()
        {
            Scan();
            EditorUtility.RevealInFinder(Path.Combine(Inbox, "Boat"));
        }

        [MenuItem("Pecio/Meshy/Elegir Blender…")]
        static void ChooseBlender()
        {
            string p = EditorUtility.OpenFilePanel("Blender", FindBlender() ?? "", "exe");
            if (!string.IsNullOrEmpty(p)) EditorPrefs.SetString(BlenderPref, p);
        }

        [MenuItem("Pecio/Meshy/Girar 180° (el modelo seleccionado)")]
        static void Turn()
        {
            string path = AssetDatabase.GetAssetPath(Selection.activeObject);
            string name = Path.GetFileNameWithoutExtension(path);
            string raw = Path.Combine(Inbox, Done, name), settings = Path.Combine(raw, "ajustes.txt");
            if (!File.Exists(settings))
            {
                EditorUtility.DisplayDialog("Meshy", $"No encuentro los originales de «{name}» en MeshyEntrada/{Done}.", "Vale");
                return;
            }
            if (running != null) { EditorUtility.DisplayDialog("Meshy", "Blender aún está preparando otro modelo.", "Vale"); return; }
            var lines = File.ReadAllLines(settings);
            Start(lines[0].Trim(), name, raw, (int.Parse(lines[1].Trim()) + 180) % 360);
        }

        [MenuItem("Pecio/Meshy/Girar 180° (el modelo seleccionado)", true)]
        static bool CanTurn() => Selection.activeObject != null && AssetDatabase.GetAssetPath(Selection.activeObject).StartsWith(ModelsRoot);
    }
}
