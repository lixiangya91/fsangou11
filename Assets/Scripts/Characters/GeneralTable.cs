using System.Collections.Generic;

namespace FSangou11.Characters
{
    [System.Serializable]
    public class GeneralDto
    {
        public string id;
        public string name;
        public string courtesy;
        public string factionId;
        public string cityId;
        public string specialty;
        public string portrait;
        public string bio;
        public int lead;
        public int war;
        public int intel;
        public int politics;
        public int charm;
        public string[] arms;
    }

    [System.Serializable]
    public class GeneralTable
    {
        public List<GeneralDto> generals = new List<GeneralDto>();
    }
}
