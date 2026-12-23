namespace Orchestra.Bundle.FrameworkBundle;

public class OrchestraApplication
{
    public string HandleTestRequest(string path)
    {
        return $"[Orchestra Kernel] Successfully handled path: {path}";
    }
}