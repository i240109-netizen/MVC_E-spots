// Modelos auxiliares usados para apresentar classificações de equipas e jogadores.
namespace e_sportsMVC.Models
{
    public class TeamStandingModel
    {
        public int TeamID { get; set; }
        public string TeamName { get; set; } = "";
        public int Wins { get; set; }
        public int Draws { get; set; }
        public int Losses { get; set; }
        public int Points { get; set; }
    }

    public class PlayerRankingModel
    {
        public int PlayerID { get; set; }
        public string PlayerName { get; set; } = "";
        public string NickName { get; set; } = "";
        public string TeamName { get; set; } = "";
        public int Points { get; set; }
    }
}