using System.Xml.Linq;
using TimeSafe.Core;

int pass = 0, fail = 0;
void Check(bool cond, string name) { if (cond) { pass++; Console.WriteLine("OK   " + name); } else { fail++; Console.WriteLine("FAIL " + name); } }

var D = (int y, int m, int d, int h = 0) => new DateTime(y, m, d, h, 0, 0);
BackupRecord R(DateTime t, BackupResult r) => new(t, r, null, "");

// --- Schedule
Check(Schedule.NextMonthly(D(2026,12,5,10), 1, 12) == D(2027,1,1,12), "Schedule: décembre -> janvier");
Check(Schedule.NextMonthly(D(2026,12,1,11), 1, 12) == D(2026,12,1,12), "Schedule: même jour avant l'heure");
Check(Schedule.NextMonthly(D(2026,12,1,12), 1, 12) == D(2027,1,1,12), "Schedule: pile à l'heure -> mois suivant");
Check(Schedule.NextMonthly(D(2026,1,30), 31, 12) == D(2026,2,28,12), "Schedule: 31 -> 28 (30 janv. -> 28 fév.)");

// --- Protection
var now = D(2026,12,5,12);
ProtectionState P(IReadOnlyList<BackupRecord> h, bool eng = true, bool cfg = true, bool con = true, bool run = false, bool tested = true)
    => ProtectionEvaluator.Evaluate(now, h, eng, cfg, con, run, tested);
var none = new List<BackupRecord>();
Check(P(none).Level == ProtectionLevel.PasProtege, "Protection: aucune sauvegarde = pas protégé");
Check(P(none, run: true).Level == ProtectionLevel.EnCours, "Protection: en cours");
Check(P(none, eng: false).Level == ProtectionLevel.PasProtege && P(none, eng: false).Detail.Contains("pas encore installé"), "Protection: moteur absent");
Check(P(none, cfg: false).Detail.Contains("Aucun disque"), "Protection: disque non choisi");
var recent = new List<BackupRecord> { R(now.AddDays(-10), BackupResult.Reussie) };
Check(P(recent).Level == ProtectionLevel.Protege, "Protection: 10 jours = protégé");
Check(P(recent, tested: false).Detail.Contains("restauration"), "Protection: signale restauration non essayée");
Check(P(recent, con: false).Detail.Contains("pas branché"), "Protection: signale disque débranché");
Check(P(new List<BackupRecord>{ R(now.AddDays(-40), BackupResult.Reussie) }).Level == ProtectionLevel.ARenouveler, "Protection: 40 jours = à renouveler");
Check(P(new List<BackupRecord>{ R(now.AddDays(-70), BackupResult.Reussie) }).Level == ProtectionLevel.PasProtege, "Protection: 70 jours = pas protégé");
var failedAfter = new List<BackupRecord> { R(now.AddDays(-10), BackupResult.Reussie), R(now.AddDays(-1), BackupResult.Echec) };
Check(P(failedAfter).Level == ProtectionLevel.ARenouveler, "Protection: échec récent après succès = à renouveler");
Check(P(new List<BackupRecord>{ R(now.AddDays(-10), BackupResult.Echec) }).Level == ProtectionLevel.PasProtege, "Protection: seul un échec = pas protégé");

// --- SafetyGuard
var ext = new List<ExternalDrive> { new("E:\\", "Sauvegarde", 500_000_000_000, 1_000_000_000_000) };
Check(!SafetyGuard.ValidateTarget("C:\\", "C:\\", ext).Ok, "Guard: refuse le disque Windows");
Check(!SafetyGuard.ValidateTarget("c:", "C:\\", ext).Ok, "Guard: refuse C: (casse/format)");
Check(!SafetyGuard.ValidateTarget(null, "C:\\", ext).Ok, "Guard: refuse sans cible");
Check(!SafetyGuard.ValidateTarget("F:\\", "C:\\", ext).Ok, "Guard: refuse disque non détecté");
Check(SafetyGuard.ValidateTarget("E:\\", "C:\\", ext).Ok, "Guard: accepte disque externe détecté");
Check(SafetyGuard.ValidateTarget("e:", "C:\\", ext).Ok, "Guard: accepte e: (casse/format)");
Check(!SafetyGuard.ValidateTarget("E:\\", "C:\\", new List<ExternalDrive>{ new("E:\\","x",0,1000)}).Ok, "Guard: refuse disque plein");

// --- Engine (faux exécuteur)
{
    var fr = new FakeRunner { Code = 0 };
    var eng = new VeeamEngine("/pf", _ => true, fr);
    var o = eng.StartBackup();
    Check(o.Result == BackupResult.Reussie && fr.LastArgs == "/backup", "Engine: code 0 => réussie, argument unique /backup");
    Check(fr.LastExe!.EndsWith("Veeam.EndPoint.Manager.exe"), "Engine: chemin Veeam.EndPoint.Manager.exe");
    fr.Code = 5; Check(eng.StartBackup().Result == BackupResult.DejaEnCours, "Engine: code 5 => déjà en cours");
    fr.Code = -1; Check(eng.StartBackup().Result == BackupResult.Echec, "Engine: code -1 => échec");
    fr.Throw = true; Check(eng.StartBackup().Result == BackupResult.Echec, "Engine: exception => échec");
    var fr2 = new FakeRunner(); var eng2 = new VeeamEngine("/pf", _ => false, fr2);
    Check(eng2.StartBackup().Result == BackupResult.MoteurIntrouvable && fr2.Calls == 0, "Engine: absent => aucun lancement");
}

// --- Store + Coordinator
var tmp = Path.Combine(Path.GetTempPath(), "timesafe-test-" + Guid.NewGuid());
Directory.CreateDirectory(tmp);
var hs = new HistoryStore(Path.Combine(tmp, "history.json"));
Check(hs.All().Count == 0, "Store: vide au départ");
hs.Add(new(D(2026,12,1), BackupResult.Reussie, 0, "ok"));
Check(hs.All().Count == 1 && hs.All()[0].Result == BackupResult.Reussie, "Store: aller-retour");
File.WriteAllText(Path.Combine(tmp, "history.json"), "{ pas du json");
Check(hs.All().Count == 0 && File.Exists(Path.Combine(tmp, "history.json.corrompu")) && File.Exists(Path.Combine(tmp, "history.json")), "Store: fichier corrompu copié, jamais supprimé");

var fr3 = new FakeRunner { Code = 0 };
var hs2 = new HistoryStore(Path.Combine(tmp, "h2.json"));
var coord = new BackupCoordinator(new VeeamEngine("/pf", _ => true, fr3), hs2, () => D(2026,12,5), () => ext, "C:\\");
var rBad = coord.RunNow(new AppConfig { TargetRoot = "C:\\" });
Check(rBad.Result == BackupResult.Refusee && fr3.Calls == 0, "Coordinator: cible = disque Windows => refus, moteur non appelé");
var rOk = coord.RunNow(new AppConfig { TargetRoot = "E:\\" });
Check(rOk.Result == BackupResult.Reussie && fr3.Calls == 1, "Coordinator: cible valide => moteur appelé");
fr3.Code = 5; coord.RunNow(new AppConfig { TargetRoot = "E:\\" });
Check(hs2.All().Count == 2, "Coordinator: 'déjà en cours' non enregistré dans l'historique");
Directory.Delete(tmp, true);

// --- TaskXml
var xml = TaskXml.Monthly(@"C:\Program Files\TimeSafe\TimeSafe.exe", 1, 12);
var doc = XDocument.Parse(xml.Substring(xml.IndexOf("<Task")));
XNamespace ns = "http://schemas.microsoft.com/windows/2004/02/mit/task";
Check(doc.Descendants(ns + "StartWhenAvailable").First().Value == "true", "TaskXml: rattrapage si PC éteint");
Check(doc.Descendants(ns + "Months").First().Elements().Count() == 12, "TaskXml: 12 mois");
Check(doc.Descendants(ns + "Arguments").First().Value == "--auto", "TaskXml: argument --auto");
Check(doc.Descendants(ns + "Command").First().Value.EndsWith("TimeSafe.exe"), "TaskXml: commande");

Console.WriteLine($"\n{pass} réussis, {fail} échecs");
return fail == 0 ? 0 : 1;

sealed class FakeRunner : IProcessRunner
{
    public int Code; public string? LastExe, LastArgs; public bool Throw; public int Calls;
    public int Run(string exe, string args) { Calls++; LastExe = exe; LastArgs = args; if (Throw) throw new InvalidOperationException("boom"); return Code; }
}
