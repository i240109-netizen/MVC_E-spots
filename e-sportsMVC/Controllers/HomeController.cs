// Controlador principal: apresenta páginas e gere as operações sobre os dados da competição.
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

        public IActionResult Index() => View();
        public IActionResult Privacy() => View();
        public IActionResult ChampionShips() => View();

        // ================= PARTIDAS =================

        public IActionResult Matches(string search)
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
            return View(matches.ToList());
        }

        public IActionResult Players(string search, int? teamId)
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
            return View(players.ToList());
        }

        public IActionResult Teams(string search)
        {
            var teams = AllTeams().AsEnumerable();

            if (!string.IsNullOrWhiteSpace(search))
                teams = teams.Where(t =>
                    t.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    t.Country.Contains(search, StringComparison.OrdinalIgnoreCase));

            ViewBag.Search = search;
            return View(teams.ToList());
        }

        public IActionResult Tournaments(string search)
        {
            var tournaments = AllTournaments().AsEnumerable();

            if (!string.IsNullOrWhiteSpace(search))
                tournaments = tournaments.Where(t =>
                    t.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    t.Game.Contains(search, StringComparison.OrdinalIgnoreCase));

            ViewBag.Search = search;
            return View(tournaments.ToList());
        }

        public IActionResult Standings(int? tournamentId)
        {
            var tournaments = AllTournaments().ToList();

            var selectedTournament = tournamentId.HasValue
                ? tournaments.FirstOrDefault(t => t.ID == tournamentId.Value)
                : tournaments.FirstOrDefault();

            if (selectedTournament == null)
                return View(new List<TeamStandingModel>());

            var standings = (selectedTournament.Teams ?? new List<TeamModel>()).Select(team =>
            {
                var teamMatches = (selectedTournament.Matches ?? new List<MatchModel>()).Where(m =>
                    m.State == MatchModel.enumState.Finished &&
                    (m.TeamAID == team.ID.ToString() || m.TeamBID == team.ID.ToString()));

                int wins = 0;
                int draws = 0;
                int losses = 0;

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
            var players = AllTeams()
                .SelectMany(t => t.Players ?? new List<PlayerModel>())
                .Select(p => new PlayerRankingModel
                {
                    PlayerID = p.ID,
                    PlayerName = p.Name,
                    NickName = p.NickName,
                    TeamName = AllTeams().FirstOrDefault(t => t.ID == p.TeamID)?.Name ?? "Sem equipa",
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
                    var teamMatches = (tournament.Matches ?? new List<MatchModel>()).Where(m =>
                        m.State == MatchModel.enumState.Finished &&
                        (m.TeamAID == team.ID.ToString() || m.TeamBID == team.ID.ToString()));

                    int wins = 0;
                    int draws = 0;

                    foreach (var match in teamMatches)
                    {
                        bool isTeamA = match.TeamAID == team.ID.ToString();
                        int ownScore = isTeamA ? match.ResultA : match.ResultB;
                        int otherScore = isTeamA ? match.ResultB : match.ResultA;

                        if (ownScore > otherScore) wins++;
                        else if (ownScore == otherScore) draws++;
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

            var tournaments = championship?.Tournaments ?? new List<TournamentModel>();

            return PartialView("_TournamentsTable", tournaments);
        }

        public IActionResult Login() => RedirectToAction("Login", "Account");

        // ================= CRIAÇÃO =================

        [HttpPost]
        public IActionResult CreateChampionShip(ChampionShipModel championship)
        {
            if (ModelState.IsValid)
            {
                championship.Tournaments ??= new List<TournamentModel>();
                DataBaseModel.ChampionShips.Add(championship);

                return RedirectToAction("ChampionShips");
            }

            return View("ChampionShips", DataBaseModel.ChampionShips);
        }

        [HttpPost]
        public IActionResult CreateTournament(TournamentModel tournament)
        {
            if (ModelState.IsValid)
            {
                tournament.Matches ??= new List<MatchModel>();
                tournament.Teams ??= new List<TeamModel>();

                var targetChamp = DataBaseModel.ChampionShips
                    .FirstOrDefault(c => c.ID == tournament.ChampionShipId);

                if (targetChamp == null)
                {
                    TempData["Error"] = "O campeonato selecionado não existe.";
                    return RedirectToAction("Tournaments");
                }

                targetChamp.Tournaments ??= new List<TournamentModel>();
                targetChamp.Tournaments.Add(tournament);
            }

            return RedirectToAction("Tournaments");
        }

        [HttpPost]
        public IActionResult CreateTeam(TeamModel team)
        {
            if (ModelState.IsValid)
            {
                team.Players ??= new List<PlayerModel>();

                var targetTournament = AllTournaments().FirstOrDefault();

                if (targetTournament != null)
                {
                    if (AllTeams().Any(t => t.ID == team.ID))
                    {
                        TempData["Error"] = "Já existe uma equipa com esse ID.";
                        return RedirectToAction("Teams");
                    }

                    targetTournament.Teams.Add(team);
                }
            }

            return RedirectToAction("Teams");
        }

        [HttpPost]
        public IActionResult CreatePlayer(PlayerModel player)
        {
            var targetTeam = AllTeams().FirstOrDefault(t => t.ID == player.TeamID);

            if (targetTeam == null)
            {
                TempData["Error"] = "A equipa selecionada não existe.";
                return RedirectToAction("Players");
            }

            if (AllTeams().SelectMany(t => t.Players ?? new List<PlayerModel>())
                .Any(p => p.ID == player.ID))
            {
                TempData["Error"] = "Já existe um jogador com esse ID.";
                return RedirectToAction("Players");
            }

            targetTeam.Players ??= new List<PlayerModel>();
            player.Points ??= new List<int>();
            targetTeam.Players.Add(player);

            TempData["Success"] = "Jogador associado à equipa com sucesso.";

            return RedirectToAction("Players");
        }

        [HttpPost]
        public IActionResult CreateMatch(MatchModel match)
        {
            var tournament = AllTournaments()
                .FirstOrDefault(t => t.ID.ToString() == match.TournamentID);

            if (tournament == null)
            {
                TempData["Error"] = "O torneio selecionado não existe.";
                return RedirectToAction("Matches");
            }

            tournament.Matches ??= new List<MatchModel>();

            if (tournament.Matches.Any(m => m.ID == match.ID))
            {
                TempData["Error"] = "Já existe uma partida com esse ID neste torneio.";
                return RedirectToAction("Matches");
            }

            if (match.TeamAID == match.TeamBID)
            {
                TempData["Error"] = "Uma equipa não pode jogar contra si própria.";
                return RedirectToAction("Matches");
            }

            bool teamAExists = (tournament.Teams ?? new List<TeamModel>())
                .Any(t => t.ID.ToString() == match.TeamAID);

            bool teamBExists = (tournament.Teams ?? new List<TeamModel>())
                .Any(t => t.ID.ToString() == match.TeamBID);

            if (!teamAExists || !teamBExists)
            {
                TempData["Error"] = "As duas equipas têm de estar inscritas no torneio selecionado.";
                return RedirectToAction("Matches");
            }

            if (match.Date == default)
            {
                TempData["Error"] = "Indica uma data válida para a partida.";
                return RedirectToAction("Matches");
            }

            match.ResultA = 0;
            match.ResultB = 0;
            match.State = GetMatchState(match);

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
                TempData["Error"] = "Só podes registar resultados de partidas que estejam a decorrer.";
                return RedirectToAction("Matches");
            }

            if (resultA < 0 || resultB < 0)
            {
                TempData["Error"] = "Os resultados não podem ser negativos.";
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
            var item = DataBaseModel.ChampionShips.FirstOrDefault(c => c.ID == id);

            if (item == null)
                return NotFound();

            return View(item);
        }

        [HttpPost]
        public IActionResult EditChampionShip(int id, string name, string? year)
        {
            var item = DataBaseModel.ChampionShips.FirstOrDefault(c => c.ID == id);

            if (item == null)
                return NotFound();

            item.Name = name;
            item.Year = year;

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
            var item = AllTournaments().FirstOrDefault(t => t.ID == id);

            if (item == null)
                return NotFound();

            return View(item);
        }

        [HttpPost]
        public IActionResult EditTournament(
            int id,
            int championShipId,
            string name,
            string game,
            TournamentModel.enumState state)
        {
            var item = AllTournaments().FirstOrDefault(t => t.ID == id);

            if (item == null)
                return NotFound();

            item.ChampionShipId = championShipId;
            item.Name = name;
            item.Game = game;
            item.State = state;

            return RedirectToAction("Tournaments");
        }


        [HttpGet]
        public IActionResult SelectChampionShip(int selectedChampionShipId)
        {
            var championship = DataBaseModel.ChampionShips
                .FirstOrDefault(c => c.ID == selectedChampionShipId);

            if (championship == null)
                return NotFound();

            var tournaments = (championship.Tournaments
                ?? new List<TournamentModel>())
                .Select(t =>
                {
                    var teams = t.Teams ?? new List<TeamModel>();

                    var teamNames = teams.ToDictionary(
                        team => team.ID.ToString(),
                        team => team.Name
                    );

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
                        })
                        .ToList();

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
                })
                .ToList();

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
                    TempData["Error"] = "Não é possível eliminar esta equipa porque está associada a partidas.";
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
            var item = AllTeams().FirstOrDefault(t => t.ID == id);

            if (item == null)
                return NotFound();

            return View(item);
        }

        [HttpPost]
        public IActionResult EditTeam(int id, int captainId, string name, string country)
        {
            var item = AllTeams().FirstOrDefault(t => t.ID == id);

            if (item == null)
                return NotFound();

            item.CaptainId = captainId;
            item.Name = name;
            item.Country = country;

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
            var item = AllTeams()
                .SelectMany(t => t.Players ?? new List<PlayerModel>())
                .FirstOrDefault(p => p.ID == id);

            if (item == null)
                return NotFound();

            return View(item);
        }

        [HttpPost]
        public IActionResult EditPlayer(
            int id,
            int teamId,
            string name,
            string nickName,
            int age)
        {
            var oldTeam = AllTeams()
                .FirstOrDefault(t => t.Players != null &&
                                     t.Players.Any(p => p.ID == id));

            var newTeam = AllTeams().FirstOrDefault(t => t.ID == teamId);

            var item = oldTeam?.Players?.FirstOrDefault(p => p.ID == id);

            if (item == null || newTeam == null)
                return NotFound();

            oldTeam!.Players!.Remove(item);

            item.TeamID = teamId;
            item.Name = name;
            item.NickName = nickName;
            item.Age = age;

            newTeam.Players ??= new List<PlayerModel>();
            newTeam.Players.Add(item);

            return RedirectToAction("Players");
        }

        // ================= PARTIDAS =================

        [HttpPost]
        public IActionResult DeleteMatch(string id)
        {
            foreach (var t in AllTournaments())
            {
                var item = t.Matches?.FirstOrDefault(m => m.ID == id);

                if (item != null)
                {
                    t.Matches!.Remove(item);
                    break;
                }
            }

            return RedirectToAction("Matches");
        }

        [HttpGet]
        public IActionResult EditMatch(string id)
        {
            var item = AllTournaments()
                .SelectMany(t => t.Matches ?? new List<MatchModel>())
                .FirstOrDefault(m => m.ID == id);

            if (item == null)
                return NotFound();

            return View(item);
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
            var tournament = AllTournaments()
                .FirstOrDefault(t => t.ID.ToString() == tournamentID);

            var item = AllTournaments()
                .SelectMany(t => t.Matches ?? new List<MatchModel>())
                .FirstOrDefault(m => m.ID == id);

            if (item == null || tournament == null)
                return NotFound();

            if (teamAID == teamBID ||
                !(tournament.Teams ?? new List<TeamModel>())
                    .Any(t => t.ID.ToString() == teamAID) ||
                !(tournament.Teams ?? new List<TeamModel>())
                    .Any(t => t.ID.ToString() == teamBID) ||
                resultA < 0 || resultB < 0)
            {
                TempData["Error"] = "Verifica as equipas inscritas e os resultados da partida.";
                return RedirectToAction("Matches");
            }

            item.TournamentID = tournamentID;
            item.Date = date;
            item.TeamAID = teamAID;
            item.TeamBID = teamBID;
            item.ResultA = resultA;
            item.ResultB = resultB;

            // O estado é calculado automaticamente pela data e hora.
            item.State = GetMatchState(item);

            return RedirectToAction("Matches");
        }

        // ================= IMPORTAÇÃO E EXPORTAÇÃO =================

        // Apresenta a página onde o utilizador pode importar ou exportar os dados.
        [HttpGet]
        public IActionResult ImportExport()
        {
            return View();
        }

        // Prepara um ficheiro JSON para ser descarregado pelo navegador.
        [HttpGet]
        public IActionResult ExportJson()
        {
            string json = DataBaseModel.ExportDataJson();
            byte[] ficheiro = Encoding.UTF8.GetBytes(json);
            return File(ficheiro, "application/json; charset=utf-8", "eSports-export.json");
        }

        // Prepara um ficheiro XML criado manualmente, sem XmlSerializer.
        [HttpGet]
        public IActionResult ExportXml()
        {
            string xml = DataBaseModel.ExportDataXML();
            byte[] ficheiro = new UTF8Encoding(true).GetBytes(xml);
            return File(ficheiro, "application/xml; charset=utf-8", "eSports-export.xml");
        }

        // Recebe um ficheiro JSON, valida-o e só depois substitui os dados atuais.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ImportJson(IFormFile ficheiro)
        {
            if (ficheiro == null || ficheiro.Length == 0)
            {
                TempData["Error"] = "Seleciona um ficheiro JSON válido.";
                return RedirectToAction(nameof(ImportExport));
            }

            if (!Path.GetExtension(ficheiro.FileName).Equals(".json", StringComparison.OrdinalIgnoreCase))
            {
                TempData["Error"] = "O ficheiro selecionado tem de ter a extensão .json.";
                return RedirectToAction(nameof(ImportExport));
            }

            try
            {
                using var leitor = new StreamReader(ficheiro.OpenReadStream(), Encoding.UTF8);
                string json = await leitor.ReadToEndAsync();
                DataBaseModel.ImportDataJson(json);
                TempData["Success"] = "Dados JSON importados com sucesso.";
            }
            catch (Exception ex) when (ex is System.Text.Json.JsonException || ex is InvalidDataException || ex is FormatException || ex is ArgumentException)
            {
                TempData["Error"] = "Não foi possível importar o JSON: " + ex.Message;
            }

            return RedirectToAction(nameof(ImportExport));
        }

        // Recebe um ficheiro XML, interpreta os elementos manualmente e valida os dados.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ImportXml(IFormFile ficheiro)
        {
            if (ficheiro == null || ficheiro.Length == 0)
            {
                TempData["Error"] = "Seleciona um ficheiro XML válido.";
                return RedirectToAction(nameof(ImportExport));
            }

            if (!Path.GetExtension(ficheiro.FileName).Equals(".xml", StringComparison.OrdinalIgnoreCase))
            {
                TempData["Error"] = "O ficheiro selecionado tem de ter a extensão .xml.";
                return RedirectToAction(nameof(ImportExport));
            }

            try
            {
                using var leitor = new StreamReader(ficheiro.OpenReadStream(), Encoding.UTF8, true);
                string xml = await leitor.ReadToEndAsync();
                DataBaseModel.ImportDataXML(xml);
                TempData["Success"] = "Dados XML importados com sucesso.";
            }
            catch (Exception ex) when (ex is System.Xml.XmlException || ex is InvalidDataException || ex is FormatException || ex is ArgumentException)
            {
                TempData["Error"] = "Não foi possível importar o XML: " + ex.Message;
            }

            return RedirectToAction(nameof(ImportExport));
        }

        // Converte um ficheiro XML diretamente para JSON, sem alterar os dados atualmente carregados.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConvertXmlToJson(IFormFile ficheiro)
        {
            if (ficheiro == null || ficheiro.Length == 0 ||
                !Path.GetExtension(ficheiro.FileName).Equals(".xml", StringComparison.OrdinalIgnoreCase))
            {
                TempData["Error"] = "Seleciona um ficheiro XML válido para converter.";
                return RedirectToAction(nameof(ImportExport));
            }

            try
            {
                using var leitor = new StreamReader(ficheiro.OpenReadStream(), Encoding.UTF8, true);
                string xml = await leitor.ReadToEndAsync();
                var dados = DataBaseModel.ParseDataXML(xml);
                byte[] json = Encoding.UTF8.GetBytes(DataBaseModel.ExportDataJson(dados));
                return File(json, "application/json; charset=utf-8", "eSports-convertido.json");
            }
            catch (Exception ex) when (ex is System.Xml.XmlException || ex is InvalidDataException || ex is FormatException || ex is ArgumentException)
            {
                TempData["Error"] = "Não foi possível converter o XML: " + ex.Message;
                return RedirectToAction(nameof(ImportExport));
            }
        }

        // Converte um ficheiro JSON diretamente para XML, sem alterar os dados atualmente carregados.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConvertJsonToXml(IFormFile ficheiro)
        {
            if (ficheiro == null || ficheiro.Length == 0 ||
                !Path.GetExtension(ficheiro.FileName).Equals(".json", StringComparison.OrdinalIgnoreCase))
            {
                TempData["Error"] = "Seleciona um ficheiro JSON válido para converter.";
                return RedirectToAction(nameof(ImportExport));
            }

            try
            {
                using var leitor = new StreamReader(ficheiro.OpenReadStream(), Encoding.UTF8, true);
                string jsonTexto = await leitor.ReadToEndAsync();
                var dados = DataBaseModel.ParseDataJson(jsonTexto);
                byte[] xml = new UTF8Encoding(true).GetBytes(DataBaseModel.ExportDataXML(dados));
                return File(xml, "application/xml; charset=utf-8", "eSports-convertido.xml");
            }
            catch (Exception ex) when (ex is System.Text.Json.JsonException || ex is InvalidDataException || ex is FormatException || ex is ArgumentException)
            {
                TempData["Error"] = "Não foi possível converter o JSON: " + ex.Message;
                return RedirectToAction(nameof(ImportExport));
            }
        }

        // ================ CRIAÇÃO DOS OBJETOS =================

        public IActionResult Create()
        {
            return View();
        }

        // ================= ERROS =================

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }
    }
}