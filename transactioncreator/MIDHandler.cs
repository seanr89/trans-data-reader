
public class MIDHandler
{
    private readonly string[] _mids;
    private readonly Random _random;

    public MIDHandler()
    {
        _mids = LoadMidsFromFile();
        _random = new Random();
    }

    public string GetRandomMID()
    {
        return _mids[_random.Next(_mids.Length)];
    }

    private string[] LoadMidsFromFile()
    {
        return File.ReadAllLines("mids.csv").Skip(1).Select(line => line.Split('|')[0]).ToArray();
    }
}