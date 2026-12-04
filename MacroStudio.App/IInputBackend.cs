namespace MacroStudio.App;

public interface IInputBackend
{
    string Name { get; }
    void Send(MacroEvent item);
}
