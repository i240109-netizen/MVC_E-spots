
using System.Diagnostics;
using System.Text;
using e_sportsMVC.Models;
using Microsoft.AspNetCore.Mvc;

namespace e_sportsMVC.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        public HomeController(ILogger<HomeController> logger)
        {
            _logger = logger;
        }

        // ================= PÁGINAS =================

        public IActionResult Index() => View();
        public IActionResult Privacy() => View();

        public IActionResult ChampionShips(int? editId)
        {
            ViewBag.ChampionShipToEdit = editId.HasValue
                ? DataBaseModel.ChampionShips.FirstOrDefault(c => c.ID == editId.Value)
                : null;

            ViewBag.EditId = editId;

            return View();
        }

        public IActionResult Matches(string search, int? editId)
        {
            UpdateMatchStates();

            var matches = AllTournaments()
                .SelectMany(t => t.Matches ?? new List<MatchModel>())
                .AsEnumerable();

            if (!string.IsNullOrWhiteSpace(search))
                matches = matches.Where(m =>
                    m.ID.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    m.TournamentID.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    m.TeamAID.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    m.TeamBID.Contains(search, StringComparison.OrdinalIgnoreCase));

            ViewBag.Search = search;

            ViewBag.EditId = editId;

            ViewBag.MatchToEdit = editId.HasValue
                ? matches.FirstOrDefault(m => m.ID == editId.Value.ToString())
                    ?? AllTournaments().SelectMany(t => t.Matches ?? new List<MatchModel>())
                        .FirstOrDefault(m => m.ID == editId.Value.ToString())
                : null;

            return View(matches.ToList());
        }

        public IActionResult Players(string search, int? teamId, int? editId)
        {
            var players = AllTeams()
                .SelectMany(t => t.Players ?? new List<PlayerModel>())
                .AsEnumerable();

            if (!string.IsNullOrWhiteSpace(search))
                players = players.Where(p =>
                    p.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    p.NickName.Contains(search, StringComparison.OrdinalIgnoreCase));

            if (teamId.HasValue)
                players = players.Where(p => p.TeamID == teamId.Value);

            ViewBag.Search = search;
            ViewBag.TeamId = teamId;
            ViewBag.Teams = AllTeams().ToList();
            ViewBag.EditId = editId;

            ViewBag.PlayerToEdit = editId.HasValue
                ? AllTeams().SelectMany(t => t.Players ?? new List<PlayerModel>())
                    .FirstOrDefault(p => p.ID == editId.Value)
                : null;

            return View(players.ToList());
        }

        public IActionResult Teams(string search, int? editId)
        {
            var teams = AllTeams().AsEnumerable();

            if (!string.IsNullOrWhiteSpace(search))
                teams = teams.Where(t =>
                    t.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    t.Country.Contains(search, StringComparison.OrdinalIgnoreCase));

            ViewBag.Search = search;

            ViewBag.EditId = editId;

            ViewBag.TeamToEdit = editId.HasValue
                ? AllTeams().FirstOrDefault(t => t.ID == editId.Value)
                : null;

            return View(teams.ToList());
        }

        public IActionResult Tournaments(string search, int? editId)
        {
            var tournaments = AllTournaments().AsEnumerable();

            if (!string.IsNullOrWhiteSpace(search))
                tournaments = tournaments.Where(t =>
                    t.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    t.Game.Contains(search, StringComparison.OrdinalIgnoreCase));

            ViewBag.Search = search;
            ViewBag.EditId = editId;

            ViewBag.TournamentToEdit = editId.HasValue
                ? AllTournaments().FirstOrDefault(t => t.ID == editId.Value)
                : null;

            return View(tournaments.ToList());
        }

        // ================= CLASSIFICAÇÕES =================

        public IActionResult Standings(int? tournamentId)
        {
            var tournaments = AllTournaments().ToList();

            var selectedTournament = tournamentId.HasValue
                ? tournaments.FirstOrDefault(t => t.ID == tournamentId.Value)
                : tournaments.FirstOrDefault();

            if (selectedTournament == null)
                return View(new List<TeamStandingModel>());

            var standings = (selectedTournament.Teams ?? new List<TeamModel>())
                .Select(team =>
                {
                    var teamMatches = (selectedTournament.Matches ?? new List<MatchModel>())
                        .Where(m => m.State == MatchModel.enumState.Finished &&
                            (m.TeamAID == team.ID.ToString() ||
                             m.TeamBID == team.ID.ToString()));

                    int wins = 0, draws = 0, losses = 0;

                    foreach (var match in teamMatches)
                    {
                        bool isTeamA = match.TeamAID == team.ID.ToString();
                        int ownScore = isTeamA ? match.ResultA : match.ResultB;
                        int otherScore = isTeamA ? match.ResultB : match.ResultA;

                        if (ownScore > otherScore) wins++;
                        else if (ownScore == otherScore) draws++;
                        else losses++;
                    }

                    return new TeamStandingModel
                    {
                        TeamID = team.ID,
                        TeamName = team.Name,
                        Wins = wins,
                        Draws = draws,
                        Losses = losses,
                        Points = wins * 3 + draws
                    };
                })
                .OrderByDescending(s => s.Points)
                .ThenByDescending(s => s.Wins)
                .ToList();

            ViewBag.Tournaments = tournaments;
            ViewBag.TournamentId = selectedTournament.ID;
            ViewBag.TournamentName = selectedTournament.Name;

            return View(standings);
        }

        public IActionResult Rankings()
        {
            var allTeams = AllTeams().ToList();

            var players = allTeams
                .SelectMany(t => t.Players ?? new List<PlayerModel>())
                .Select(p => new PlayerRankingModel
                {
                    PlayerID = p.ID,
                    PlayerName = p.Name,
                    NickName = p.NickName,
                    TeamName = allTeams.FirstOrDefault(t => t.ID == p.TeamID)?.Name ?? "Sem equipa",
                    Points = p.Points?.Sum() ?? 0
                })
                .OrderByDescending(p => p.Points)
                .Take(3)
                .ToList();

            var teams = new List<TeamStandingModel>();

            foreach (var tournament in AllTournaments())
            {
                foreach (var team in tournament.Teams ?? new List<TeamModel>())
                {
                    var matches = (tournament.Matches ?? new List<MatchModel>())
                        .Where(m => m.State == MatchModel.enumState.Finished &&
                            (m.TeamAID == team.ID.ToString() ||
                             m.TeamBID == team.ID.ToString()));

                    int wins = 0, draws = 0;

                    foreach (var match in matches)
                    {
                        bool isTeamA = match.TeamAID == team.ID.ToString();
                        int own = isTeamA ? match.ResultA : match.ResultB;
                        int other = isTeamA ? match.ResultB : match.ResultA;

                        if (own > other) wins++;
                        else if (own == other) draws++;
                    }

                    teams.Add(new TeamStandingModel
                    {
                        TeamID = team.ID,
                        TeamName = team.Name,
                        Wins = wins,
                        Draws = draws,
                        Points = wins * 3 + draws
                    });
                }
            }

            ViewBag.TopPlayers = players;
            ViewBag.TopTeams = teams
                .OrderByDescending(t => t.Points)
                .ThenByDescending(t => t.Wins)
                .Take(3)
                .ToList();

            return View();
        }

        public IActionResult TournamentsTable(int championshipId)
        {
            var championship = DataBaseModel.ChampionShips
                .FirstOrDefault(c => c.ID == championshipId);

            return PartialView("_TournamentsTable",
                championship?.Tournaments ?? new List<TournamentModel>());
        }

        public IActionResult Login() => RedirectToAction("Login", "Account");

        // ================= VALIDAÇÕES =================

        private static bool NomeIgual(string? a, string? b) =>
            string.Equals(a?.Trim(), b?.Trim(), StringComparison.OrdinalIgnoreCase);

        private static bool CampeonatoNomeExiste(string? nome, int? ignorarId = null) =>
            DataBaseModel.ChampionShips.Any(c =>
                c.ID != ignorarId && NomeIgual(c.Name, nome));

        private static bool TorneioNomeExiste(string? nome, int? ignorarId = null) =>
            AllTournaments().Any(t =>
                t.ID != ignorarId && NomeIgual(t.Name, nome));

        private static bool EquipaNomeExiste(string? nome, int? ignorarId = null) =>
            AllTeams().Any(t =>
                t.ID != ignorarId && NomeIgual(t.Name, nome));

        private static bool JogadorNicknameExiste(string? nickname, int? ignorarId = null) =>
            AllTeams().SelectMany(t => t.Players ?? new List<PlayerModel>())
                .Any(p => p.ID != ignorarId && NomeIgual(p.NickName, nickname));

        private void Erro(string mensagem) => TempData["Error"] = mensagem;

        // ================= CRIAÇÃO =================

        [HttpPost]
        public IActionResult CreateChampionShip(ChampionShipModel championship)
        {
            if (championship == null || championship.ID <= 0 ||
                string.IsNullOrWhiteSpace(championship.Name) ||
                string.IsNullOrWhiteSpace(championship.Year) ||
                !int.TryParse(championship.Year, out int ano) ||
                ano < 1900 || ano > 2100)
            {
                Erro("Preenche um ID positivo, um nome e um ano válido (1900-2100).");
                return RedirectToAction("ChampionShips");
            }

            if (DataBaseModel.ChampionShips.Any(c => c.ID == championship.ID))
            {
                Erro("Já existe um campeonato com esse ID.");
                return RedirectToAction("ChampionShips");
            }

            if (CampeonatoNomeExiste(championship.Name))
            {
                Erro("Já existe um campeonato com esse nome.");
                return RedirectToAction("ChampionShips");
            }

            championship.Name = championship.Name.Trim();
            championship.Year = championship.Year.Trim();
            championship.Tournaments ??= new List<TournamentModel>();

            DataBaseModel.ChampionShips.Add(championship);

            TempData["Success"] = "Campeonato criado com sucesso.";
            return RedirectToAction("ChampionShips");
        }

        [HttpPost]
        public IActionResult CreateTournament(TournamentModel tournament)
        {
            if (tournament == null || tournament.ID <= 0 ||
                string.IsNullOrWhiteSpace(tournament.Name) ||
                string.IsNullOrWhiteSpace(tournament.Game) ||
                !Enum.IsDefined(tournament.State))
            {
                Erro("Preenche um ID positivo, o nome, o jogo e um estado válido para o torneio.");
                return RedirectToAction("Tournaments");
            }

            var targetChampionship = DataBaseModel.ChampionShips
                .FirstOrDefault(c => c.ID == tournament.ChampionShipId);

            if (targetChampionship == null)
            {
                Erro("O campeonato selecionado não existe.");
                return RedirectToAction("Tournaments");
            }

            if (AllTournaments().Any(t => t.ID == tournament.ID))
            {
                Erro("Já existe um torneio com esse ID.");
                return RedirectToAction("Tournaments");
            }

            if (TorneioNomeExiste(tournament.Name))
            {
                Erro("Já existe um torneio com esse nome.");
                return RedirectToAction("Tournaments");
            }

            tournament.Name = tournament.Name.Trim();
            tournament.Game = tournament.Game.Trim();
            tournament.Matches ??= new List<MatchModel>();
            tournament.Teams ??= new List<TeamModel>();

            targetChampionship.Tournaments ??= new List<TournamentModel>();
            targetChampionship.Tournaments.Add(tournament);

            TempData["Success"] = "Torneio criado com sucesso.";
            return RedirectToAction("Tournaments");
        }

        [HttpPost]
        public IActionResult CreateTeam(TeamModel team)
        {
            if (team == null || team.ID <= 0 ||
                string.IsNullOrWhiteSpace(team.Name) ||
                string.IsNullOrWhiteSpace(team.Country))
            {
                Erro("Preenche um ID positivo, o nome e o país da equipa.");
                return RedirectToAction("Teams");
            }

            if (AllTeams().Any(t => t.ID == team.ID))
            {
                Erro("Já existe uma equipa com esse ID.");
                return RedirectToAction("Teams");
            }

            if (EquipaNomeExiste(team.Name))
            {
                Erro("Já existe uma equipa com esse nome.");
                return RedirectToAction("Teams");
            }

            var targetTournament = AllTournaments().FirstOrDefault();

            if (targetTournament == null)
            {
                Erro("Não existem torneios onde possa ser criada uma equipa.");
                return RedirectToAction("Teams");
            }

            team.Name = team.Name.Trim();
            team.Country = team.Country.Trim();
            team.Players ??= new List<PlayerModel>();

            targetTournament.Teams ??= new List<TeamModel>();
            targetTournament.Teams.Add(team);

            TempData["Success"] = "Equipa criada com sucesso.";
            return RedirectToAction("Teams");
        }

        [HttpPost]
        public IActionResult CreatePlayer(PlayerModel player)
        {
            if (player == null || player.ID <= 0 ||
                string.IsNullOrWhiteSpace(player.Name) ||
                string.IsNullOrWhiteSpace(player.NickName) ||
                player.Age < 1 || player.Age > 100)
            {
                Erro("Preenche um ID positivo, nome, nickname e uma idade válida.");
                return RedirectToAction("Players");
            }

            var targetTeam = AllTeams().FirstOrDefault(t => t.ID == player.TeamID);

            if (targetTeam == null)
            {
                Erro("A equipa selecionada não existe.");
                return RedirectToAction("Players");
            }

            var players = AllTeams()
                .SelectMany(t => t.Players ?? new List<PlayerModel>());

            if (players.Any(p => p.ID == player.ID))
            {
                Erro("Já existe um jogador com esse ID.");
                return RedirectToAction("Players");
            }

            if (JogadorNicknameExiste(player.NickName))
            {
                Erro("Esse nickname já está a ser utilizado por outro jogador.");
                return RedirectToAction("Players");
            }

            player.Name = player.Name.Trim();
            player.NickName = player.NickName.Trim();
            player.Points ??= new List<int>();

            if (player.Points.Any(p => p < 0))
            {
                Erro("As pontuações não podem ser negativas.");
                return RedirectToAction("Players");
            }

            targetTeam.Players ??= new List<PlayerModel>();
            targetTeam.Players.Add(player);

            TempData["Success"] = "Jogador associado à equipa com sucesso.";
            return RedirectToAction("Players");
        }

        [HttpPost]
        public IActionResult CreateMatch(MatchModel match)
        {
            if (match == null || string.IsNullOrWhiteSpace(match.ID) ||
                match.ID.Trim().Length > 20 || match.Date == default)
            {
                Erro("Indica um ID de partida e uma data válidos.");
                return RedirectToAction("Matches");
            }

            var tournament = AllTournaments()
                .FirstOrDefault(t => t.ID.ToString() == match.TournamentID);

            if (tournament == null)
            {
                Erro("O torneio selecionado não existe.");
                return RedirectToAction("Matches");
            }

            if (AllTournaments().SelectMany(t => t.Matches ?? new List<MatchModel>())
                .Any(m => NomeIgual(m.ID, match.ID)))
            {
                Erro("Já existe uma partida com esse ID.");
                return RedirectToAction("Matches");
            }

            if (match.TeamAID == match.TeamBID)
            {
                Erro("Uma equipa não pode jogar contra si própria.");
                return RedirectToAction("Matches");
            }

            bool teamAExists = (tournament.Teams ?? new List<TeamModel>())
                .Any(t => t.ID.ToString() == match.TeamAID);

            bool teamBExists = (tournament.Teams ?? new List<TeamModel>())
                .Any(t => t.ID.ToString() == match.TeamBID);

            if (!teamAExists || !teamBExists)
            {
                Erro("As duas equipas têm de estar inscritas no torneio selecionado.");
                return RedirectToAction("Matches");
            }

            match.ID = match.ID.Trim();
            match.TournamentID = tournament.ID.ToString();
            match.ResultA = 0;
            match.ResultB = 0;
            match.State = GetMatchState(match);

            tournament.Matches ??= new List<MatchModel>();
            tournament.Matches.Add(match);

            TempData["Success"] = "Partida agendada com sucesso.";
            return RedirectToAction("Matches");
        }

        [HttpPost]
        public IActionResult RecordMatchResult(string id, int resultA, int resultB)
        {
            var match = AllTournaments()
                .SelectMany(t => t.Matches ?? new List<MatchModel>())
                .FirstOrDefault(m => m.ID == id);

            if (match == null)
                return NotFound();

            match.State = GetMatchState(match);

            if (match.State != MatchModel.enumState.InProgress)
            {
                Erro("Só podes registar resultados de partidas que estejam a decorrer.");
                return RedirectToAction("Matches");
            }

            if (resultA < 0 || resultB < 0)
            {
                Erro("Os resultados não podem ser negativos.");
                return RedirectToAction("Matches");
            }

            match.ResultA = resultA;
            match.ResultB = resultB;

            TempData["Success"] = "Resultado registado com sucesso.";
            return RedirectToAction("Matches");
        }

        // ================= ESTADO DAS PARTIDAS =================

        private static MatchModel.enumState GetMatchState(MatchModel match)
        {
            DateTime now = DateTime.Now;

            if (now < match.Date)
                return MatchModel.enumState.NotStarted;

            if (now >= match.Date.AddMinutes(90))
                return MatchModel.enumState.Finished;

            return MatchModel.enumState.InProgress;
        }

        private static void UpdateMatchStates()
        {
            foreach (var match in AllTournaments()
                .SelectMany(t => t.Matches ?? new List<MatchModel>()))
            {
                match.State = GetMatchState(match);
            }
        }

        // ================= MÉTODOS AUXILIARES =================

        private static IEnumerable<TournamentModel> AllTournaments() =>
            DataBaseModel.ChampionShips.SelectMany(c =>
                c.Tournaments ?? new List<TournamentModel>());

        private static IEnumerable<TeamModel> AllTeams() =>
            AllTournaments().SelectMany(t =>
                t.Teams ?? new List<TeamModel>());

        // ================= CAMPEONATOS =================

        [HttpPost]
        public IActionResult DeleteChampionShip(int id)
        {
            var item = DataBaseModel.ChampionShips.FirstOrDefault(c => c.ID == id);

            if (item != null)
                DataBaseModel.ChampionShips.Remove(item);

            return RedirectToAction("ChampionShips");
        }

        [HttpGet]
        public IActionResult EditChampionShip(int id)
        {
            if (!DataBaseModel.ChampionShips.Any(c => c.ID == id))
                return NotFound();

            return RedirectToAction("ChampionShips", new { editId = id });
        }

        [HttpPost]
        public IActionResult EditChampionShip(int id, string name, string? year)
        {
            var item = DataBaseModel.ChampionShips.FirstOrDefault(c => c.ID == id);

            if (item == null)
                return NotFound();

            if (string.IsNullOrWhiteSpace(name) ||
                string.IsNullOrWhiteSpace(year) ||
                !int.TryParse(year, out int ano) ||
                ano < 1900 || ano > 2100)
            {
                Erro("O nome e o ano do campeonato são obrigatórios. O ano deve estar entre 1900 e 2100.");
                return RedirectToAction("ChampionShips", new { editId = id });
            }

            if (CampeonatoNomeExiste(name, id))
            {
                Erro("Já existe outro campeonato com esse nome.");
                return RedirectToAction("ChampionShips", new { editId = id });
            }

            item.Name = name.Trim();
            item.Year = year.Trim();

            TempData["Success"] = "Campeonato atualizado com sucesso.";
            return RedirectToAction("ChampionShips");
        }

        // ================= TORNEIOS =================

        [HttpPost]
        public IActionResult DeleteTournament(int id)
        {
            foreach (var c in DataBaseModel.ChampionShips)
            {
                var item = c.Tournaments?.FirstOrDefault(t => t.ID == id);

                if (item != null)
                {
                    c.Tournaments!.Remove(item);
                    break;
                }
            }

            return RedirectToAction("Tournaments");
        }

        [HttpGet]
        public IActionResult EditTournament(int id)
        {
            if (!AllTournaments().Any(t => t.ID == id))
                return NotFound();

            return RedirectToAction("Tournaments", new { editId = id });
        }

        [HttpPost]
        public IActionResult EditTournament(
            int id, int championShipId, string name,
            string game, TournamentModel.enumState state)
        {
            var item = AllTournaments().FirstOrDefault(t => t.ID == id);
            var newChampionship = DataBaseModel.ChampionShips
                .FirstOrDefault(c => c.ID == championShipId);

            if (item == null)
                return NotFound();

            if (newChampionship == null ||
                string.IsNullOrWhiteSpace(name) ||
                string.IsNullOrWhiteSpace(game) ||
                !Enum.IsDefined(state))
            {
                Erro("Seleciona um campeonato existente e preenche o nome, jogo e estado.");
                return RedirectToAction("Tournaments", new { editId = id });
            }

            if (TorneioNomeExiste(name, id))
            {
                Erro("Já existe outro torneio com esse nome.");
                return RedirectToAction("Tournaments", new { editId = id });
            }

            var oldChampionship = DataBaseModel.ChampionShips
                .FirstOrDefault(c => c.Tournaments?.Any(t => t.ID == id) == true);

            if (oldChampionship == null)
                return NotFound();

            if (oldChampionship.ID != newChampionship.ID)
            {
                oldChampionship.Tournaments!.Remove(item);
                newChampionship.Tournaments ??= new List<TournamentModel>();
                newChampionship.Tournaments.Add(item);
            }

            item.ChampionShipId = championShipId;
            item.Name = name.Trim();
            item.Game = game.Trim();
            item.State = state;

            TempData["Success"] = "Torneio atualizado com sucesso.";
            return RedirectToAction("Tournaments");
        }

        // ================= SELEÇÃO DE CAMPEONATO =================

        [HttpGet]
        public IActionResult SelectChampionShip(int selectedChampionShipId)
        {
            var championship = DataBaseModel.ChampionShips
                .FirstOrDefault(c => c.ID == selectedChampionShipId);

            if (championship == null)
                return NotFound();

            var tournaments = (championship.Tournaments ?? new List<TournamentModel>())
                .Select(t =>
                {
                    var teams = t.Teams ?? new List<TeamModel>();

                    var teamNames = teams.ToDictionary(
                        team => team.ID.ToString(),
                        team => team.Name);

                    var matches = (t.Matches ?? new List<MatchModel>())
                        .OrderBy(m => m.Date)
                        .Select(m => new
                        {
                            id = m.ID,
                            date = m.Date,
                            teamAId = m.TeamAID,
                            teamBId = m.TeamBID,
                            teamAName = teamNames.GetValueOrDefault(m.TeamAID, "Unknown"),
                            teamBName = teamNames.GetValueOrDefault(m.TeamBID, "Unknown"),
                            resultA = m.ResultA,
                            resultB = m.ResultB,
                            state = m.State.ToString()
                        }).ToList();

                    return new
                    {
                        id = t.ID,
                        championShipId = t.ChampionShipId,
                        name = t.Name,
                        game = t.Game,
                        state = t.State.ToString(),
                        teams = teams.Select(team => new
                        {
                            id = team.ID,
                            name = team.Name
                        }).ToList(),
                        matches
                    };
                }).ToList();

            return Json(tournaments);
        }

        // ================= EQUIPAS =================

        [HttpPost]
        public IActionResult DeleteTeam(int id)
        {
            foreach (var tournament in AllTournaments())
            {
                var item = tournament.Teams?.FirstOrDefault(t => t.ID == id);

                if (item == null)
                    continue;

                bool hasMatches = (tournament.Matches ?? new List<MatchModel>())
                    .Any(m => m.TeamAID == id.ToString() ||
                              m.TeamBID == id.ToString());

                if (hasMatches)
                {
                    Erro("Não é possível eliminar esta equipa porque está associada a partidas.");
                    return RedirectToAction("Teams");
                }

                tournament.Teams!.Remove(item);
                break;
            }

            return RedirectToAction("Teams");
        }

        [HttpGet]
        public IActionResult EditTeam(int id)
        {
            if (!AllTeams().Any(t => t.ID == id))
                return NotFound();

            return RedirectToAction("Teams", new { editId = id });
        }

        [HttpPost]
        public IActionResult EditTeam(int id, int captainId, string name, string country)
        {
            var item = AllTeams().FirstOrDefault(t => t.ID == id);

            if (item == null)
                return NotFound();

            if (string.IsNullOrWhiteSpace(name) ||
                string.IsNullOrWhiteSpace(country))
            {
                Erro("O nome e o país da equipa são obrigatórios.");
                return RedirectToAction("Teams", new { editId = id });
            }

            if (EquipaNomeExiste(name, id))
            {
                Erro("Já existe outra equipa com esse nome.");
                return RedirectToAction("Teams", new { editId = id });
            }

            item.CaptainId = captainId;
            item.Name = name.Trim();
            item.Country = country.Trim();

            TempData["Success"] = "Equipa atualizada com sucesso.";
            return RedirectToAction("Teams");
        }

        // ================= JOGADORES =================

        [HttpPost]
        public IActionResult DeletePlayer(int id)
        {
            foreach (var team in AllTeams())
            {
                var item = team.Players?.FirstOrDefault(p => p.ID == id);

                if (item != null)
                {
                    team.Players!.Remove(item);
                    break;
                }
            }

            return RedirectToAction("Players");
        }

        [HttpGet]
        public IActionResult EditPlayer(int id)
        {
            if (!AllTeams().SelectMany(t => t.Players ?? new List<PlayerModel>())
                .Any(p => p.ID == id))
                return NotFound();

            return RedirectToAction("Players", new { editId = id });
        }

        [HttpPost]
        public IActionResult EditPlayer(
            int id, int teamId, string name, string nickName, int age)
        {
            var oldTeam = AllTeams()
                .FirstOrDefault(t => t.Players?.Any(p => p.ID == id) == true);

            var newTeam = AllTeams().FirstOrDefault(t => t.ID == teamId);
            var item = oldTeam?.Players?.FirstOrDefault(p => p.ID == id);

            if (item == null || newTeam == null)
                return NotFound();

            if (string.IsNullOrWhiteSpace(name) ||
                string.IsNullOrWhiteSpace(nickName) ||
                age < 1 || age > 100)
            {
                Erro("Preenche o nome, nickname e uma idade válida.");
                return RedirectToAction("Players", new { editId = id });
            }

            if (JogadorNicknameExiste(nickName, id))
            {
                Erro("Esse nickname já está a ser utilizado por outro jogador.");
                return RedirectToAction("Players", new { editId = id });
            }

            oldTeam!.Players!.Remove(item);

            item.TeamID = teamId;
            item.Name = name.Trim();
            item.NickName = nickName.Trim();

            newTeam.Players ??= new List<PlayerModel>();
            newTeam.Players.Add(item);

            TempData["Success"] = "Jogador atualizado com sucesso.";
            return RedirectToAction("Players");
        }

        // ================= PARTIDAS =================

        [HttpPost]
        public IActionResult DeleteMatch(string id)
        {
            foreach (var tournament in AllTournaments())
            {
                var item = tournament.Matches?.FirstOrDefault(m => m.ID == id);

                if (item != null)
                {
                    tournament.Matches!.Remove(item);
                    break;
                }
            }

            return RedirectToAction("Matches");
        }

        [HttpGet]
        public IActionResult EditMatch(string id)
        {
            if (!AllTournaments().SelectMany(t => t.Matches ?? new List<MatchModel>())
                .Any(m => m.ID == id))
                return NotFound();

            // O ID das partidas é string.
            return RedirectToAction("Matches", new
            {
                editId = id
            });
        }

        [HttpPost]
        public IActionResult EditMatch(
            string id,
            string tournamentID,
            DateTime date,
            string teamAID,
            string teamBID,
            int resultA,
            int resultB,
            MatchModel.enumState state)
        {
            var oldTournament = AllTournaments()
                .FirstOrDefault(t => t.Matches?.Any(m => m.ID == id) == true);

            var newTournament = AllTournaments()
                .FirstOrDefault(t => t.ID.ToString() == tournamentID);

            var item = oldTournament?.Matches?.FirstOrDefault(m => m.ID == id);

            if (item == null || newTournament == null)
                return NotFound();

            if (date == default ||
                string.IsNullOrWhiteSpace(teamAID) ||
                string.IsNullOrWhiteSpace(teamBID) ||
                resultA < 0 || resultB < 0 ||
                teamAID == teamBID ||
                !(newTournament.Teams ?? new List<TeamModel>())
                    .Any(t => t.ID.ToString() == teamAID) ||
                !(newTournament.Teams ?? new List<TeamModel>())
                    .Any(t => t.ID.ToString() == teamBID))
            {
                Erro("Verifica a data, as equipas inscritas e os resultados da partida.");
                return RedirectToAction("Matches", new { editId = id });
            }

            if (oldTournament!.ID != newTournament.ID)
            {
                oldTournament.Matches!.Remove(item);
                newTournament.Matches ??= new List<MatchModel>();
                newTournament.Matches.Add(item);
            }

            item.TournamentID = tournamentID;
            item.Date = date;
            item.TeamAID = teamAID;
            item.TeamBID = teamBID;
            item.ResultA = resultA;
            item.ResultB = resultB;
            item.State = GetMatchState(item);

            TempData["Success"] = "Partida atualizada com sucesso.";
            return RedirectToAction("Matches");
        }

        // ================= IMPORTAÇÃO E EXPORTAÇÃO =================

        [HttpGet]
        public IActionResult ImportExport()
        {
            return View();
        }

        [HttpGet]
        public IActionResult ExportJson()
        {
            string json = DataBaseModel.ExportDataJson();
            byte[] ficheiro = Encoding.UTF8.GetBytes(json);

            return File(ficheiro, "application/json; charset=utf-8",
                "eSports-export.json");
        }

        [HttpGet]
        public IActionResult ExportXml()
        {
            string xml = DataBaseModel.ExportDataXML();
            byte[] ficheiro = new UTF8Encoding(true).GetBytes(xml);

            return File(ficheiro, "application/xml; charset=utf-8",
                "eSports-export.xml");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ImportJson(IFormFile ficheiro)
        {
            if (ficheiro == null || ficheiro.Length == 0)
            {
                Erro("Seleciona um ficheiro JSON válido.");
                return RedirectToAction(nameof(ImportExport));
            }

            if (!Path.GetExtension(ficheiro.FileName)
                .Equals(".json", StringComparison.OrdinalIgnoreCase))
            {
                Erro("O ficheiro selecionado tem de ter a extensão .json.");
                return RedirectToAction(nameof(ImportExport));
            }

            try
            {
                using var leitor = new StreamReader(
                    ficheiro.OpenReadStream(), Encoding.UTF8);

                string json = await leitor.ReadToEndAsync();

                DataBaseModel.ImportDataJson(json);

                TempData["Success"] = "Dados JSON importados com sucesso.";
            }
            catch (Exception ex) when (
                ex is System.Text.Json.JsonException ||
                ex is InvalidDataException ||
                ex is FormatException ||
                ex is ArgumentException)
            {
                Erro("Não foi possível importar o JSON: " + ex.Message);
            }

            return RedirectToAction(nameof(ImportExport));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ImportXml(IFormFile ficheiro)
        {
            if (ficheiro == null || ficheiro.Length == 0)
            {
                Erro("Seleciona um ficheiro XML válido.");
                return RedirectToAction(nameof(ImportExport));
            }

            if (!Path.GetExtension(ficheiro.FileName)
                .Equals(".xml", StringComparison.OrdinalIgnoreCase))
            {
                Erro("O ficheiro selecionado tem de ter a extensão .xml.");
                return RedirectToAction(nameof(ImportExport));
            }

            try
            {
                using var leitor = new StreamReader(
                    ficheiro.OpenReadStream(), Encoding.UTF8, true);

                string xml = await leitor.ReadToEndAsync();

                DataBaseModel.ImportDataXML(xml);

                TempData["Success"] = "Dados XML importados com sucesso.";
            }
            catch (Exception ex) when (
                ex is System.Xml.XmlException ||
                ex is InvalidDataException ||
                ex is FormatException ||
                ex is ArgumentException)
            {
                Erro("Não foi possível importar o XML: " + ex.Message);
            }

            return RedirectToAction(nameof(ImportExport));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConvertXmlToJson(IFormFile ficheiro)
        {
            if (ficheiro == null || ficheiro.Length == 0 ||
                !Path.GetExtension(ficheiro.FileName)
                    .Equals(".xml", StringComparison.OrdinalIgnoreCase))
            {
                Erro("Seleciona um ficheiro XML válido para converter.");
                return RedirectToAction(nameof(ImportExport));
            }

            try
            {
                using var leitor = new StreamReader(
                    ficheiro.OpenReadStream(), Encoding.UTF8, true);

                string xml = await leitor.ReadToEndAsync();

                var dados = DataBaseModel.ParseDataXML(xml);

                byte[] json = Encoding.UTF8.GetBytes(
                    DataBaseModel.ExportDataJson(dados));

                return File(json, "application/json; charset=utf-8",
                    "eSports-convertido.json");
            }
            catch (Exception ex) when (
                ex is System.Xml.XmlException ||
                ex is InvalidDataException ||
                ex is FormatException ||
                ex is ArgumentException)
            {
                Erro("Não foi possível converter o XML: " + ex.Message);
                return RedirectToAction(nameof(ImportExport));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConvertJsonToXml(IFormFile ficheiro)
        {
            if (ficheiro == null || ficheiro.Length == 0 ||
                !Path.GetExtension(ficheiro.FileName)
                    .Equals(".json", StringComparison.OrdinalIgnoreCase))
            {
                Erro("Seleciona um ficheiro JSON válido para converter.");
                return RedirectToAction(nameof(ImportExport));
            }

            try
            {
                using var leitor = new StreamReader(
                    ficheiro.OpenReadStream(), Encoding.UTF8, true);

                string jsonTexto = await leitor.ReadToEndAsync();

                var dados = DataBaseModel.ParseDataJson(jsonTexto);

                byte[] xml = new UTF8Encoding(true).GetBytes(
                    DataBaseModel.ExportDataXML(dados));

                return File(xml, "application/xml; charset=utf-8",
                    "eSports-convertido.xml");
            }
            catch (Exception ex) when (
                ex is System.Text.Json.JsonException ||
                ex is InvalidDataException ||
                ex is FormatException ||
                ex is ArgumentException)
            {
                Erro("Não foi possível converter o JSON: " + ex.Message);
                return RedirectToAction(nameof(ImportExport));
            }
        }

        // ================= CRIAÇÃO DE OBJETOS =================

        public IActionResult Create()
        {
            return View();
        }

        // ================= ERROS =================

        [ResponseCache(
            Duration = 0,
            Location = ResponseCacheLocation.None,
            NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }
    }
}
