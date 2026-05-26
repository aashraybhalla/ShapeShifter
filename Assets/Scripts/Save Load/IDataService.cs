using System.Collections.Generic;
public interface IDataService
{
    void Save(GameData data, bool overwrite = true);
    GameData Load(string name, out bool fileExists);
    void Delete(string name);
    void DeleteAll();
    IEnumerable<string> ListSaves();
}
