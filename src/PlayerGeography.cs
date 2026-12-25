using System.Collections.Generic;
using System.IO;

namespace FM09
{
    public sealed class Nation
    {
        readonly Mapping map;
        public int BaseAddress { get; private set; }
        internal Nation(Mapping map, int address) { this.map = map; BaseAddress = address; }
        internal static Nation At(Mapping map, int address)
        {
            return address > 0 ? new Nation(map, address) : null;
        }

        public int ID { get { return (int)map.Raw(BaseAddress, "Nation.get_ID"); } }
        public string Name { get { return map.Name(checked(BaseAddress + map.Offset("CountryOffsets.Name"))); } }
    }

    public sealed class City
    {
        readonly Mapping map;
        public int BaseAddress { get; private set; }
        internal City(Mapping map, int address) { this.map = map; BaseAddress = address; }

        public int ID { get { return (int)map.Raw(BaseAddress, "City.get_ID"); } }
        public string Name { get { return map.Name(checked(BaseAddress + map.Offset("CityOffsets.Name"))); } }
        public int NationAddress { get { return (int)map.Raw(BaseAddress, "City.get_Nation"); } }
        public Nation Nation { get { return FM09.Nation.At(map, NationAddress); } }
    }

    internal static class PlayerRelations
    {
        // Player.get_RelationsAddress/Total/Relations (060004A4-060004A6).
        internal static IReadOnlyList<Nation> OtherNationalities(Mapping map, int player)
        {
            var result = new List<Nation>();
            int descriptor = map.Int(checked(player + map.Offset("PlayerOffsets.RelationsAddress")));
            if (descriptor == 0) return result.AsReadOnly();
            if (descriptor < 0) throw new InvalidDataException("Descritor de relações inválido");
            int count = map.Byte(checked(descriptor + 4));
            if (count >= 100) return null;
            if (count == 0) return result.AsReadOnly();
            int start = map.Int(descriptor);
            if (start <= 0) throw new InvalidDataException("Lista de relações sem endereço");

            const byte Country = 2, OtherNationality = 9;
            for (int i = 0; i < count; i++)
            {
                int entry = checked(start + 8 * i);
                if (map.Byte(checked(entry + 4)) != Country ||
                    map.Byte(checked(entry + 6)) != OtherNationality) continue;
                Nation nation = Nation.At(map, map.Int(entry));
                if (nation != null) result.Add(nation);
            }
            return result.AsReadOnly();
        }
    }
}
