namespace WebAppSportFoodStore.Models
{
    public class ManagerStatsVm
    {
        // KPI
        public int TotalOrders { get; set; }
        public int CompletedOrders { get; set; }   // статус 7
        public int InProgressOrders { get; set; }  // статус 5-6
        public int NewOrders { get; set; }

        // По курьерам
        public List<string> CourierNames { get; set; } = new();
        public List<int> CourierCompletedOrders { get; set; } = new();

        // По статусам
        public List<string> StatusLabels { get; set; } = new();
        public List<int> StatusCounts { get; set; } = new();
    }
}
