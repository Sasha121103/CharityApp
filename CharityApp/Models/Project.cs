using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace CharityApp.Models
{
    public class Project : INotifyPropertyChanged
    {
        private int _id;
        public int Id { get => _id; set { _id = value; OnPropertyChanged(); } }

        private string _name;
        public string Name { get => _name; set { _name = value; OnPropertyChanged(); } }

        private string _description;
        public string Description { get => _description; set { _description = value; OnPropertyChanged(); } }

        private int _orgId;
        public int OrgId { get => _orgId; set { _orgId = value; OnPropertyChanged(); } }

        private int _volunteersNeeded;
        public int VolunteersNeeded { get => _volunteersNeeded; set { _volunteersNeeded = value; OnPropertyChanged(); } }

        private string _city;
        public string City { get => _city; set { _city = value; OnPropertyChanged(); } }

        private string _address;
        public string Address { get => _address; set { _address = value; OnPropertyChanged(); } }

        private int _postalIndex;
        public int PostalIndex { get => _postalIndex; set { _postalIndex = value; OnPropertyChanged(); } }

        private double _rating;
        public double Rating { get => _rating; set { _rating = value; OnPropertyChanged(); } }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}