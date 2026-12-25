namespace FM09
{
    public sealed class Nation : IRelationTarget
    {
        readonly Mapping map;
        public int BaseAddress { get; private set; }
        internal Nation(Mapping map, int address) { this.map = map; BaseAddress = address; }
        internal static Nation At(Mapping map, int address)
        {
            return address > 0 ? new Nation(map, address) : null;
        }

        public string DisplayedName { get { return Name; } }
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
}
