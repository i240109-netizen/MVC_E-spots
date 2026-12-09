using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Xml.Linq;

namespace e_sportsMVC.Models
{
    /// <summary>
    /// Guarda os dados utilizados pela aplicação e disponibiliza operações de importação e exportação.
    /// </summary>
    public static class DataBaseModel
    {
        // Listas principais que simulam a base de dados da aplicação.
        private static List<UserModel> m_Users = new();
        private static List<ChampionShipModel> m_ChampionShips = new();
        private static List<int> m_UsersIDs = new();
        private static List<int> m_MatchsIDs = new();
        private static List<int> m_PlayersIDs = new();
        private static List<int> m_TeamsIDs = new();
        private static List<int> m_TournamentsIDs = new();

        // Dados de exemplo para a aplicação arrancar com conteúdo.
        private static readonly List<MatchModel> testMatchs = new()
        {
            new MatchModel
            {
                ID = "1", TournamentID = "1", Date = DateTime.Now.AddDays(-1),
                TeamAID = "1", TeamBID = "2", ResultA = 2, ResultB = 1,
                State = MatchModel.enumState.Finished
            },
            new MatchModel
            {
                ID = "2", TournamentID = "1", Date = DateTime.Now.AddHours(2),
                TeamAID = "1", TeamBID = "2", ResultA = 0, ResultB = 0,
                State = MatchModel.enumState.InProgress
            },
            new MatchModel
            {
                ID = "3", TournamentID = "1", Date = DateTime.Now.AddDays(3),
                TeamAID = "1", TeamBID = "2", ResultA = 8, ResultB = 5,
                State = MatchModel.enumState.NotStarted
            }
        };

        // Opções comuns para tornar o JSON legível e aceitar nomes de propriedades sem distinção entre maiúsculas/minúsculas.
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter() }
        };

        public static List<int> UsersIDs { get => m_UsersIDs; set => m_UsersIDs = value; }
        public static List<int> MatchsIDs { get => m_MatchsIDs; set => m_MatchsIDs = value; }
        public static List<int> PlayersIDs { get => m_PlayersIDs; set => m_PlayersIDs = value; }
        public static List<int> TeamsIDs { get => m_TeamsIDs; set => m_TeamsIDs = value; }
        public static List<int> TournamentsIDs { get => m_TournamentsIDs; set => m_TournamentsIDs = value; }

        public static List<UserModel> Users
        {
            get => m_Users;
            set => m_Users = value;
        }

        public static List<ChampionShipModel> ChampionShips
        {
            get => m_ChampionShips;
            set => m_ChampionShips = value;
        }

        /// <summary>
        /// Carrega os dados iniciais apenas quando ainda não existem campeonatos.
        /// </summary>
        public static void StartData()
        {
            // Não substituir a lista se já existirem utilizadores registados.
            if (Users.Count == 0)
            {
                Users = new List<UserModel>
                {
                    new UserModel(1, "Admin", "admin@gmail.com", UserModel.enumRole.Admin, "123456789"),
                    new UserModel(2, "Manager", "captain@gmail.com", UserModel.enumRole.Manager, "123456789"),
                    new UserModel(3, "User", "user@gmail.com", UserModel.enumRole.User, "123456789")
                };
            }

            // Evita repor os dados de exemplo sempre que o método é chamado.
            if (ChampionShips.Count > 0)
                return;


            // Métodos auxiliares para criar equipas, jogadores e partidas de teste.
            TeamModel CriarEquipa(int id, string nome, int quantidadeJogadores)
            {
                var jogadores = Enumerable.Range(1, quantidadeJogadores)
                    .Select(i => new PlayerModel(
                        id * 10 + i,
                        id,
                        $"Player {i} - {nome}",
                        $"Player{id}_{i}",
                        18 + i,
                        new List<int> { 50 + i, 60 + i }
                    )).ToList();

                return new TeamModel(
                    id,
                    (id % 3) + 1,
                    nome,
                    "Portugal",
                    jogadores
                );
            }

            MatchModel CriarPartida(
                string id,
                string torneioId,
                int equipaA,
                int equipaB,
                int dias,
                int resultadoA,
                int resultadoB,
                MatchModel.enumState estado)
            {
                return new MatchModel
                {
                    ID = id,
                    TournamentID = torneioId,
                    Date = DateTime.Now.AddDays(dias),
                    TeamAID = equipaA.ToString(),
                    TeamBID = equipaB.ToString(),
                    ResultA = resultadoA,
                    ResultB = resultadoB,
                    State = estado
                };
            }


            ChampionShips = new List<ChampionShipModel>
            {
                // CAMPEONATO 1 - EASports
                new ChampionShipModel(1, "EASports", "2026", new List<TournamentModel>
                {
                    new TournamentModel(
                        1, 1, "Tournament 1", "GTA VI",
                        TournamentModel.enumState.InProgress,
                        new List<TeamModel>
                        {
                            new TeamModel(1, 1, "Team A", "Moon", new List<PlayerModel>
                            {
                                new PlayerModel(1, 1, "Dude", "BestPlayerAlive2009", 17, new List<int>{50, 50}),
                                new PlayerModel(2, 1, "SecondDude", "AlmostBestPlayerAlive2010", 16, new List<int>{0, 49})
                            }),
                            new TeamModel(2, 3, "Team B", "Moon", new List<PlayerModel>
                            {
                                new PlayerModel(3, 2, "JustName", "JustPlayer", 20, new List<int>{12, 88}),
                                new PlayerModel(4, 2, "Who", "Who's There?", 23, new List<int>{23, 11})
                            })
                        },
                        new List<MatchModel>(testMatchs)
                    ),

                    new TournamentModel(
                        2, 1, "Tournament 2", "Counter-Strike 2",
                        TournamentModel.enumState.InProgress,
                        new List<TeamModel>
                        {
                            CriarEquipa(3, "Team C", 3),
                            CriarEquipa(4, "Team D", 3),
                            CriarEquipa(5, "Team E", 3),
                            CriarEquipa(6, "Team F", 3),
                            CriarEquipa(7, "Team G", 3)
                        },
                        new List<MatchModel>
                        {
                            CriarPartida("4", "2", 3, 4, -4, 2, 0, MatchModel.enumState.Finished),
                            CriarPartida("5", "2", 5, 6, -3, 1, 2, MatchModel.enumState.Finished),
                            CriarPartida("6", "2", 3, 5, -1, 0, 0, MatchModel.enumState.InProgress),
                            CriarPartida("7", "2", 3, 7, 2, 0, 0, MatchModel.enumState.NotStarted)
                        }
                    ),

                    new TournamentModel(
                        3, 1, "Tournament 3", "League of Legends",
                        TournamentModel.enumState.InProgress,
                        new List<TeamModel>
                        {
                            CriarEquipa(8, "Team H", 4),
                            CriarEquipa(9, "Team I", 4),
                            CriarEquipa(10, "Team J", 4),
                            CriarEquipa(11, "Team K", 4),
                            CriarEquipa(12, "Team L", 4),
                            CriarEquipa(13, "Team M", 4),
                            CriarEquipa(14, "Team N", 4),
                            CriarEquipa(15, "Team O", 4)
                        },
                        new List<MatchModel>
                        {
                            CriarPartida("8", "3", 8, 9, -6, 2, 1, MatchModel.enumState.Finished),
                            CriarPartida("9", "3", 10, 11, -5, 0, 2, MatchModel.enumState.Finished),
                            CriarPartida("10", "3", 12, 13, -4, 2, 0, MatchModel.enumState.Finished),
                            CriarPartida("11", "3", 14, 15, -3, 1, 2, MatchModel.enumState.Finished),
                            CriarPartida("12", "3", 8, 10, -1, 1, 0, MatchModel.enumState.InProgress),
                            CriarPartida("13", "3", 12, 15, 1, 0, 0, MatchModel.enumState.NotStarted),
                            CriarPartida("14", "3", 8, 12, 3, 0, 0, MatchModel.enumState.NotStarted)
                        }
                    )
                }),

                // CAMPEONATO 2 - Valorant
                new ChampionShipModel(2, "Valorant Championship", "2026", new List<TournamentModel>
                {
                    new TournamentModel(
                        4, 2, "Valorant Open", "Valorant",
                        TournamentModel.enumState.InProgress,
                        new List<TeamModel>
                        {
                            CriarEquipa(16, "Phoenix", 5),
                            CriarEquipa(17, "Viper", 5),
                            CriarEquipa(18, "Jett", 5),
                            CriarEquipa(19, "Sage", 5)
                        },
                        new List<MatchModel>
                        {
                            CriarPartida("15", "4", 16, 17, -3, 13, 8, MatchModel.enumState.Finished),
                            CriarPartida("16", "4", 18, 19, -2, 10, 13, MatchModel.enumState.Finished),
                            CriarPartida("17", "4", 16, 18, 1, 0, 0, MatchModel.enumState.NotStarted)
                        }
                    ),

                    new TournamentModel(
                        5, 2, "Valorant Masters", "Valorant",
                        TournamentModel.enumState.NotStarted,
                        new List<TeamModel>
                        {
                            CriarEquipa(20, "Reyna", 5),
                            CriarEquipa(21, "Omen", 5),
                            CriarEquipa(22, "Killjoy", 5),
                            CriarEquipa(23, "Raze", 5),
                            CriarEquipa(24, "Cypher", 5),
                            CriarEquipa(25, "Breach", 5)
                        },
                        new List<MatchModel>
                        {
                            CriarPartida("18", "5", 20, 21, 5, 0, 0, MatchModel.enumState.NotStarted),
                            CriarPartida("19", "5", 22, 23, 6, 0, 0, MatchModel.enumState.NotStarted),
                            CriarPartida("20", "5", 24, 25, 7, 0, 0, MatchModel.enumState.NotStarted)
                        }
                    )
                }),

                // CAMPEONATO 3 - Rocket League
                new ChampionShipModel(3, "Rocket League Championship", "2026", new List<TournamentModel>
                {
                    new TournamentModel(
                        6, 3, "Rocket League Cup", "Rocket League",
                        TournamentModel.enumState.InProgress,
                        new List<TeamModel>
                        {
                            CriarEquipa(26, "Blue Wolves", 3),
                            CriarEquipa(27, "Red Dragons", 3),
                            CriarEquipa(28, "Golden Eagles", 3),
                            CriarEquipa(29, "Black Panthers", 3),
                            CriarEquipa(30, "White Tigers", 3)
                        },
                        new List<MatchModel>
                        {
                            CriarPartida("21", "6", 26, 27, -5, 4, 2, MatchModel.enumState.Finished),
                            CriarPartida("22", "6", 28, 29, -4, 3, 5, MatchModel.enumState.Finished),
                            CriarPartida("23", "6", 26, 28, -2, 0, 0, MatchModel.enumState.InProgress),
                            CriarPartida("24", "6", 27, 30, 2, 0, 0, MatchModel.enumState.NotStarted)
                        }
                    )
                })
            };


        }

        // ======================== JSON ========================

        /// <summary>
        /// Converte todos os campeonatos para texto JSON.
        /// </summary>
        public static string ExportDataJson()
        {
            return ExportDataJson(ChampionShips);
        }

        // Converte uma lista recebida para JSON, permitindo também fazer conversões entre formatos.
        public static string ExportDataJson(List<ChampionShipModel> campeonatos)
        {
            return JsonSerializer.Serialize(campeonatos, JsonOptions);
        }

        /// <summary>
        /// Lê JSON e substitui os campeonatos atuais apenas se o conteúdo for válido.
        /// </summary>
        public static void ImportDataJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                throw new InvalidDataException("O ficheiro JSON está vazio.");

            ChampionShips = ParseDataJson(json);
        }

        // Analisa JSON e devolve os objetos sem alterar imediatamente os dados atuais.
        public static List<ChampionShipModel> ParseDataJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                throw new InvalidDataException("O ficheiro JSON está vazio.");

            // A desserialização JSON reconstrói os objetos e as respetivas listas.
            var dados = JsonSerializer.Deserialize<List<ChampionShipModel>>(json, JsonOptions);

            if (dados == null)
                throw new InvalidDataException("O ficheiro JSON não contém uma lista de campeonatos válida.");

            ValidarDadosImportados(dados);
            return dados;
        }

        // ======================== XML MANUAL ========================

        /// <summary>
        /// Cria o XML manualmente com elementos, sem utilizar XmlSerializer.
        /// </summary>
        public static string ExportDataXML()
        {
            return ExportDataXML(ChampionShips);
        }

        // Cria XML a partir de uma lista recebida, sem recorrer a XmlSerializer.
        public static string ExportDataXML(List<ChampionShipModel> campeonatos)
        {
            // Cada nível da estrutura é escrito explicitamente para controlar o formato XML.
            var raiz = new XElement("eSports",
                new XAttribute("versao", "1"),
                new XElement("Campeonatos",
                    campeonatos.Select(c => new XElement("Campeonato",
                        new XElement("ID", c.ID),
                        new XElement("Nome", c.Name ?? string.Empty),
                        new XElement("Ano", c.Year ?? string.Empty),
                        new XElement("Torneios",
                            (c.Tournaments ?? new List<TournamentModel>()).Select(t => new XElement("Torneio",
                                new XElement("ID", t.ID),
                                new XElement("CampeonatoID", t.ChampionShipId),
                                new XElement("Nome", t.Name ?? string.Empty),
                                new XElement("Jogo", t.Game ?? string.Empty),
                                new XElement("Estado", t.State.ToString()),
                                new XElement("Equipas",
                                    (t.Teams ?? new List<TeamModel>()).Select(team => new XElement("Equipa",
                                        new XElement("ID", team.ID),
                                        new XElement("CapitaoID", team.CaptainId),
                                        new XElement("Nome", team.Name ?? string.Empty),
                                        new XElement("Pais", team.Country ?? string.Empty),
                                        new XElement("Jogadores",
                                            (team.Players ?? new List<PlayerModel>()).Select(player => new XElement("Jogador",
                                                new XElement("ID", player.ID),
                                                new XElement("EquipaID", player.TeamID),
                                                new XElement("Nome", player.Name ?? string.Empty),
                                                new XElement("Nickname", player.NickName ?? string.Empty),
                                                new XElement("Idade", player.Age),
                                                new XElement("Pontos", (player.Points ?? new List<int>()).Select(p => new XElement("Ponto", p)))
                                            ))
                                        )
                                    ))
                                ),
                                new XElement("Partidas",
                                    (t.Matches ?? new List<MatchModel>()).Select(m => new XElement("Partida",
                                        new XElement("ID", m.ID ?? string.Empty),
                                        new XElement("TorneioID", m.TournamentID ?? string.Empty),
                                        new XElement("Data", m.Date.ToString("O", CultureInfo.InvariantCulture)),
                                        new XElement("EquipaAID", m.TeamAID ?? string.Empty),
                                        new XElement("EquipaBID", m.TeamBID ?? string.Empty),
                                        new XElement("ResultadoA", m.ResultA),
                                        new XElement("ResultadoB", m.ResultB),
                                        new XElement("Estado", m.State.ToString())
                                    ))
                                )
                            ))
                        )
                    ))
                )
            );

            return new XDocument(new XDeclaration("1.0", "utf-8", "yes"), raiz).ToString();
        }

        /// <summary>
        /// Lê o XML elemento a elemento, sem utilizar XmlSerializer.
        /// </summary>
        public static void ImportDataXML(string xml)
        {
            ChampionShips = ParseDataXML(xml);
        }

        // Analisa o XML e devolve os objetos sem alterar imediatamente os dados atuais.
        public static List<ChampionShipModel> ParseDataXML(string xml)
        {
            if (string.IsNullOrWhiteSpace(xml))
                throw new InvalidDataException("O ficheiro XML está vazio.");

            // O documento é analisado como XML e os objetos são construídos manualmente.
            var documento = XDocument.Parse(xml);
            var raiz = documento.Root;

            if (raiz == null || raiz.Name != "eSports")
                throw new InvalidDataException("A estrutura do ficheiro XML não é reconhecida.");

            var campeonatosElement = raiz.Element("Campeonatos");
            if (campeonatosElement == null)
                throw new InvalidDataException("O XML não contém a secção dos campeonatos.");

            var dados = campeonatosElement.Elements("Campeonato").Select(c => new ChampionShipModel
            {
                ID = LerInt(c, "ID"),
                Name = LerTexto(c, "Nome"),
                Year = LerTexto(c, "Ano"),
                Tournaments = (c.Element("Torneios")?.Elements("Torneio") ?? Enumerable.Empty<XElement>())
                    .Select(t => new TournamentModel
                    {
                        ID = LerInt(t, "ID"),
                        ChampionShipId = LerInt(t, "CampeonatoID"),
                        Name = LerTexto(t, "Nome"),
                        Game = LerTexto(t, "Jogo"),
                        State = LerEnum<TournamentModel.enumState>(t, "Estado"),
                        Teams = (t.Element("Equipas")?.Elements("Equipa") ?? Enumerable.Empty<XElement>())
                            .Select(team => new TeamModel
                            {
                                ID = LerInt(team, "ID"),
                                CaptainId = LerInt(team, "CapitaoID"),
                                Name = LerTexto(team, "Nome"),
                                Country = LerTexto(team, "Pais"),
                                Players = (team.Element("Jogadores")?.Elements("Jogador") ?? Enumerable.Empty<XElement>())
                                    .Select(player => new PlayerModel
                                    {
                                        ID = LerInt(player, "ID"),
                                        TeamID = LerInt(player, "EquipaID"),
                                        Name = LerTexto(player, "Nome"),
                                        NickName = LerTexto(player, "Nickname"),
                                        Age = LerInt(player, "Idade"),
                                        Points = (player.Element("Pontos")?.Elements("Ponto") ?? Enumerable.Empty<XElement>())
                                            .Select(p => int.Parse(p.Value, CultureInfo.InvariantCulture)).ToList()
                                    }).ToList()
                            }).ToList(),
                        Matches = (t.Element("Partidas")?.Elements("Partida") ?? Enumerable.Empty<XElement>())
                            .Select(m => new MatchModel
                            {
                                ID = LerTexto(m, "ID"),
                                TournamentID = LerTexto(m, "TorneioID"),
                                Date = DateTime.Parse(LerTexto(m, "Data"), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
                                TeamAID = LerTexto(m, "EquipaAID"),
                                TeamBID = LerTexto(m, "EquipaBID"),
                                ResultA = LerInt(m, "ResultadoA"),
                                ResultB = LerInt(m, "ResultadoB"),
                                State = LerEnum<MatchModel.enumState>(m, "Estado")
                            }).ToList()
                    }).ToList()
            }).ToList();

            ValidarDadosImportados(dados);
            return dados;
        }

        // Lê um elemento de texto e devolve uma cadeia vazia quando o elemento é opcional.
        private static string LerTexto(XElement elemento, string nome)
        {
            return elemento.Element(nome)?.Value ?? string.Empty;
        }

        // Converte um elemento num número inteiro e gera um erro claro se o valor não for válido.
        private static int LerInt(XElement elemento, string nome)
        {
            return int.Parse(LerTexto(elemento, nome), CultureInfo.InvariantCulture);
        }

        // Converte o texto para o tipo enumerado indicado e rejeita valores desconhecidos.
        private static T LerEnum<T>(XElement elemento, string nome) where T : struct, Enum
        {
            string valor = LerTexto(elemento, nome);
            if (!Enum.TryParse<T>(valor, true, out var resultado) || !Enum.IsDefined(resultado))
                throw new FormatException($"O valor '{valor}' não é válido para o campo {nome}.");

            return resultado;
        }

        // Verifica os dados básicos antes de substituir a informação que já está carregada na aplicação.
        private static void ValidarDadosImportados(List<ChampionShipModel> dados)
        {
            if (dados.Any(c => c == null || c.ID < 0 || string.IsNullOrWhiteSpace(c.Name)))
                throw new InvalidDataException("Existem campeonatos com dados inválidos.");

            // Os identificadores dos campeonatos não podem estar repetidos.
            if (dados.Select(c => c.ID).Distinct().Count() != dados.Count)
                throw new InvalidDataException("Existem campeonatos com identificadores repetidos.");

            // IDs e nomes são únicos em toda a aplicação, não apenas dentro do objeto pai.
            var todosTorneios = dados.SelectMany(c => c.Tournaments ?? new List<TournamentModel>()).ToList();
            var todasEquipas = todosTorneios.SelectMany(t => t.Teams ?? new List<TeamModel>()).ToList();
            var todosJogadores = todasEquipas.SelectMany(e => e.Players ?? new List<PlayerModel>()).ToList();
            var todasPartidas = todosTorneios.SelectMany(t => t.Matches ?? new List<MatchModel>()).ToList();

            if (dados.Select(c => c.Name.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() != dados.Count)
                throw new InvalidDataException("Existem campeonatos com nomes repetidos.");
            if (todosTorneios.Select(t => t.ID).Distinct().Count() != todosTorneios.Count)
                throw new InvalidDataException("Existem torneios com identificadores repetidos.");
            if (todosTorneios.Select(t => t.Name.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() != todosTorneios.Count)
                throw new InvalidDataException("Existem torneios com nomes repetidos.");
            if (todasEquipas.Select(e => e.ID).Distinct().Count() != todasEquipas.Count)
                throw new InvalidDataException("Existem equipas com identificadores repetidos.");
            if (todasEquipas.Select(e => e.Name.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() != todasEquipas.Count)
                throw new InvalidDataException("Existem equipas com nomes repetidos.");
            if (todosJogadores.Select(j => j.ID).Distinct().Count() != todosJogadores.Count)
                throw new InvalidDataException("Existem jogadores com identificadores repetidos.");
            if (todosJogadores.Select(j => j.NickName.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() != todosJogadores.Count)
                throw new InvalidDataException("Existem jogadores com nicknames repetidos.");
            if (todasPartidas.Select(m => m.ID.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() != todasPartidas.Count)
                throw new InvalidDataException("Existem partidas com identificadores repetidos.");

            foreach (var campeonato in dados)
            {
                campeonato.Tournaments ??= new List<TournamentModel>();
                if (campeonato.Tournaments.Any(t => t == null || t.ID < 0 || string.IsNullOrWhiteSpace(t.Name)))
                    throw new InvalidDataException("Existe um torneio com dados inválidos.");

                // Cada torneio deve ter um identificador único dentro do campeonato.
                if (campeonato.Tournaments.Select(t => t.ID).Distinct().Count() != campeonato.Tournaments.Count)
                    throw new InvalidDataException("Existem torneios repetidos no mesmo campeonato.");

                foreach (var torneio in campeonato.Tournaments)
                {
                    if (torneio.ChampionShipId != campeonato.ID || !Enum.IsDefined(torneio.State))
                        throw new InvalidDataException("O torneio contém uma associação ou um estado inválido.");

                    torneio.Teams ??= new List<TeamModel>();
                    torneio.Matches ??= new List<MatchModel>();

                    if (torneio.Teams.Any(t => t == null || t.ID < 0 || string.IsNullOrWhiteSpace(t.Name)))
                        throw new InvalidDataException("Existe uma equipa com dados inválidos.");
                    if (torneio.Teams.Select(t => t.ID).Distinct().Count() != torneio.Teams.Count)
                        throw new InvalidDataException("Existem equipas repetidas no mesmo torneio.");

                    foreach (var equipa in torneio.Teams)
                    {
                        equipa.Players ??= new List<PlayerModel>();
                        if (equipa.Players.Any(j => j == null || j.ID < 0 || string.IsNullOrWhiteSpace(j.Name) || j.Age < 0))
                            throw new InvalidDataException("Existe um jogador com dados inválidos.");
                        if (equipa.Players.Select(j => j.ID).Distinct().Count() != equipa.Players.Count)
                            throw new InvalidDataException("Existem jogadores repetidos na mesma equipa.");

                        foreach (var jogador in equipa.Players)
                        {
                            if (jogador.TeamID != equipa.ID)
                                throw new InvalidDataException("Um jogador está associado a uma equipa diferente da equipa onde aparece.");
                            jogador.Points ??= new List<int>();
                            if (jogador.Points.Any(p => p < 0))
                                throw new InvalidDataException("As pontuações dos jogadores não podem ser negativas.");
                        }
                    }

                    // Confirma que as partidas usam duas equipas inscritas e resultados válidos.
                    if (torneio.Matches.Any(m => m == null || string.IsNullOrWhiteSpace(m.ID) ||
                        m.ResultA < 0 || m.ResultB < 0 || !Enum.IsDefined(m.State)))
                        throw new InvalidDataException("Existe uma partida com dados inválidos.");
                    if (torneio.Matches.Select(m => m.ID).Distinct().Count() != torneio.Matches.Count)
                        throw new InvalidDataException("Existem partidas repetidas no mesmo torneio.");

                    foreach (var partida in torneio.Matches)
                    {
                        bool equipaAExiste = torneio.Teams.Any(e => e.ID.ToString() == partida.TeamAID);
                        bool equipaBExiste = torneio.Teams.Any(e => e.ID.ToString() == partida.TeamBID);
                        if (!equipaAExiste || !equipaBExiste || partida.TeamAID == partida.TeamBID ||
                            partida.TournamentID != torneio.ID.ToString())
                            throw new InvalidDataException("Uma partida referencia equipas ou um torneio que não existem.");
                    }
                }
            }
        }
    }
}
