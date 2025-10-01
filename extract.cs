using System;
using System.IO;
using cAlgo.API;
namespace cAlgo.Robots
{
    [Robot(TimeZone = TimeZones.UTC)]
    public class TickDataExporter : Robot
    {
        [Parameter("File Name", DefaultValue = "eurusd_ticks.csv")]
        public string FileName { get; set; }
        private StreamWriter _writer;
        protected override void OnStart()
        {
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "cAlgoExports");
            Directory.CreateDirectory(folder);

            string fullPath = Path.Combine(folder, FileName);

            _writer = new StreamWriter(fullPath, false); // false = overwrite
            _writer.WriteLine("timestamp,price");
            Print("Starting tick export to: {0}", fullPath);
        }
        protected override void OnTick()
        {
            _writer.WriteLine($"{Server.Time:yyyy-MM-dd HH:mm:ss.fff},{Symbol.Bid}");
        }
        protected override void OnStop()
        {
            if (_writer != null)
            {
                _writer.Close();
                _writer.Dispose();
            }
            Print("Finished tick export.");
        }
    }
}
