namespace Opn.Revit.UI
{
    /// <summary>
    /// Линк для выпадающего списка: имя и числовой id
    /// </summary>
    public sealed class LinkItem
    {
        public LinkItem(int id, string name)
        {
            Id = id;
            Name = name;
        }

        public int Id { get; private set;  }
        public string Name { get; private set; }

    }
}
