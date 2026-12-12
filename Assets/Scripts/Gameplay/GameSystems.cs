namespace FSangou11.Gameplay
{
    /// <summary>通用命令系统接口（预留给脚本化的命令分发）。</summary>
    public interface ICommandSystem
    {
        bool CanExecute(string commandId);
        void Execute(string commandId, object payload);
    }

    /// <summary>内政系统接口（由 DomesticSystem 实现）。</summary>
    public interface IDomesticSystem
    {
        int CollectTax(string cityId);
        bool Develop(string cityId, string facility);
    }
}
