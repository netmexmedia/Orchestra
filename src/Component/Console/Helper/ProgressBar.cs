using Orchestra.Contracts.Console;

namespace Orchestra.Component.Console.Helper;

public class ProgressBar(IOutput output, int max = 0)
{
    private int _max = Math.Max(0, max);
    private int _step;
    private string _message = string.Empty;
    private bool _started;

    public int MaxSteps => _max;
    public int Progress => _step;
    public double ProgressPercent => _max > 0 ? (double)_step / _max : 0;
    public int BarWidth { get; set; } = 28;
    public char BarChar { get; set; } = '=';
    public char EmptyBarChar { get; set; } = '-';
    public char ProgressChar { get; set; } = '>';

    public void SetMessage(string message) => _message = message;

    public void Start(int? max = null)
    {
        if (max is { } m)
            _max = Math.Max(0, m);

        _step = 0;
        _started = true;
        Display();
    }

    public void Advance(int step = 1) => SetProgress(_step + step);

    public void SetProgress(int step)
    {
        if (!_started)
            Start();

        if (_max > 0 && step > _max)
            _max = step;

        _step = Math.Max(0, step);
        Display();
    }

    public void Finish()
    {
        if (!_started)
            Start();

        if (_max > 0)
            _step = _max;

        Display();
        output.WriteLine();
    }

    public void Display()
    {
        if (output.IsQuiet)
            return;

        if (_max > 0)
        {
            var percent = (int)Math.Round(ProgressPercent * 100);
            var completeBars = (int)Math.Floor(ProgressPercent * BarWidth);
            var emptyBars = Math.Max(0, BarWidth - completeBars - (completeBars < BarWidth ? 1 : 0));
            var bar = new string(BarChar, completeBars)
                + (completeBars < BarWidth ? ProgressChar.ToString() : string.Empty)
                + new string(EmptyBarChar, emptyBars);

            var msgPart = string.IsNullOrEmpty(_message) ? string.Empty : $" {_message}";
            output.Write($"\r {_step,4}/{_max} [{bar}] {percent,3}%{msgPart}");
        }
        else
        {
            var msgPart = string.IsNullOrEmpty(_message) ? string.Empty : $" {_message}";
            output.Write($"\r {_step}{msgPart}");
        }
    }
}
