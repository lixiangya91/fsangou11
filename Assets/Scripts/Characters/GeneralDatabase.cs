using System.Collections.Generic;

namespace FSangou11.Characters
{
    /// <summary>武将数据库：按 Id 索引，并提供从 JSON DTO 构建的方法。</summary>
    public class GeneralDatabase
    {
        readonly Dictionary<string, GeneralData> byId = new Dictionary<string, GeneralData>();

        public IEnumerable<GeneralData> All { get { return byId.Values; } }
        public int Count { get { return byId.Count; } }

        public void Add(GeneralData general)
        {
            if (general == null || string.IsNullOrEmpty(general.Id)) return;
            byId[general.Id] = general;
        }

        public GeneralData Get(string id)
        {
            GeneralData value;
            if (!string.IsNullOrEmpty(id) && byId.TryGetValue(id, out value)) return value;
            return null;
        }

        public List<GeneralData> GetMany(IEnumerable<string> ids)
        {
            List<GeneralData> result = new List<GeneralData>();
            if (ids == null) return result;
            foreach (string id in ids)
            {
                GeneralData g = Get(id);
                if (g != null) result.Add(g);
            }
            return result;
        }

        public static GeneralDatabase Build(GeneralTable table)
        {
            GeneralDatabase db = new GeneralDatabase();
            if (table == null || table.generals == null) return db;

            for (int i = 0; i < table.generals.Count; i++)
            {
                GeneralDto dto = table.generals[i];
                if (dto == null) continue;

                GeneralData g = new GeneralData
                {
                    Id = dto.id,
                    Name = dto.name,
                    Courtesy = dto.courtesy,
                    FactionId = dto.factionId,
                    CityId = dto.cityId,
                    PortraitKey = string.IsNullOrEmpty(dto.portrait) ? dto.id : dto.portrait,
                    Bio = dto.bio,
                    SpecialtyId = string.IsNullOrEmpty(dto.specialty) ? "none" : dto.specialty,
                    Stats = new GeneralStats(dto.lead, dto.war, dto.intel, dto.politics, dto.charm)
                };

                if (dto.arms != null && dto.arms.Length == 6)
                {
                    g.ArmsGrades = dto.arms;
                }

                db.Add(g);
            }
            return db;
        }
    }
}
