namespace Waybill.DataGenerator.Generation;

/// <summary>
/// Where senders and recipients live. Senders are in Croatia, weighted roughly by city size;
/// recipients abroad are in countries whose postal codes have five digits, as the domain requires.
/// </summary>
public static class Places
{
    public static IReadOnlyList<(Place Value, int Weight)> Domestic { get; } =
    [
        (new("Zagreb", "10000", "HR"), 30),
        (new("Split", "21000", "HR"), 10),
        (new("Rijeka", "51000", "HR"), 8),
        (new("Osijek", "31000", "HR"), 6),
        (new("Zadar", "23000", "HR"), 5),
        (new("Pula", "52100", "HR"), 4),
        (new("Slavonski Brod", "35000", "HR"), 3),
        (new("Karlovac", "47000", "HR"), 3),
        (new("Varaždin", "42000", "HR"), 3),
        (new("Šibenik", "22000", "HR"), 3),
        (new("Sisak", "44000", "HR"), 3),
        (new("Dubrovnik", "20000", "HR"), 3),
        (new("Bjelovar", "43000", "HR"), 2),
        (new("Koprivnica", "48000", "HR"), 2),
        (new("Čakovec", "40000", "HR"), 2),
        (new("Vukovar", "32000", "HR"), 2),
        (new("Požega", "34000", "HR"), 2),
        (new("Virovitica", "33000", "HR"), 2),
        (new("Krapina", "49000", "HR"), 2),
        (new("Gospić", "53000", "HR"), 1),
    ];

    public static IReadOnlyList<(Place Value, int Weight)> Abroad { get; } =
    [
        (new("Berlin", "10117", "DE"), 4),
        (new("München", "80331", "DE"), 3),
        (new("Hamburg", "20095", "DE"), 2),
        (new("Milano", "20121", "IT"), 3),
        (new("Roma", "00184", "IT"), 2),
        (new("Trieste", "34121", "IT"), 2),
        (new("Paris", "75001", "FR"), 2),
        (new("Lyon", "69001", "FR"), 1),
        (new("Madrid", "28001", "ES"), 1),
        (new("Barcelona", "08001", "ES"), 1),
    ];

    public static IReadOnlyDictionary<string, Country> Countries { get; } =
        new Dictionary<string, Country>
        {
            ["HR"] = new(
                "HR",
                [
                    "Ana",
                    "Ivan",
                    "Marija",
                    "Luka",
                    "Petra",
                    "Marko",
                    "Ivana",
                    "Josip",
                    "Katarina",
                    "Tomislav",
                    "Lucija",
                    "Filip",
                    "Mia",
                    "Matej",
                    "Ema",
                    "Ante",
                    "Nika",
                    "Davor",
                    "Sara",
                    "Domagoj",
                ],
                [
                    "Horvat",
                    "Kovačević",
                    "Babić",
                    "Marić",
                    "Jurić",
                    "Novak",
                    "Kovačić",
                    "Knežević",
                    "Vuković",
                    "Marković",
                    "Petrović",
                    "Matić",
                    "Tomić",
                    "Pavlović",
                    "Božić",
                    "Blažević",
                    "Grgić",
                    "Pavić",
                    "Radić",
                    "Perić",
                ],
                [
                    "Ilica",
                    "Vukovarska ulica",
                    "Savska cesta",
                    "Ulica kralja Zvonimira",
                    "Frankopanska ulica",
                    "Zagrebačka ulica",
                    "Školska ulica",
                    "Kolodvorska ulica",
                    "Ulica Stjepana Radića",
                    "Ulica Ante Starčevića",
                    "Obala",
                    "Primorska ulica",
                ],
                ["+38591", "+38592", "+38595", "+38597", "+38598", "+38599"],
                7
            ),
            ["DE"] = new(
                "DE",
                ["Lukas", "Anna", "Felix", "Lena", "Jonas", "Marie", "Paul", "Sophie"],
                [
                    "Müller",
                    "Schmidt",
                    "Schneider",
                    "Fischer",
                    "Weber",
                    "Wagner",
                    "Becker",
                    "Hoffmann",
                ],
                ["Hauptstraße", "Bahnhofstraße", "Schillerstraße", "Gartenstraße", "Lindenweg"],
                ["+49151", "+49160", "+49170"],
                8
            ),
            ["IT"] = new(
                "IT",
                ["Marco", "Giulia", "Luca", "Chiara", "Matteo", "Sara", "Andrea", "Francesca"],
                ["Rossi", "Russo", "Ferrari", "Esposito", "Bianchi", "Romano", "Colombo", "Ricci"],
                ["Via Roma", "Via Garibaldi", "Corso Italia", "Via Dante", "Via Mazzini"],
                ["+39320", "+39333", "+39347"],
                7
            ),
            ["FR"] = new(
                "FR",
                ["Louis", "Emma", "Gabriel", "Jade", "Hugo", "Léa", "Jules", "Chloé"],
                ["Martin", "Bernard", "Dubois", "Thomas", "Robert", "Richard", "Petit", "Durand"],
                ["Rue de la République", "Avenue Victor Hugo", "Rue Pasteur", "Boulevard Voltaire"],
                ["+336", "+337"],
                8
            ),
            ["ES"] = new(
                "ES",
                ["Hugo", "Lucía", "Martín", "Sofía", "Pablo", "Martina", "Daniel", "Julia"],
                ["García", "Martínez", "López", "Sánchez", "Pérez", "Gómez", "Martín", "Ruiz"],
                ["Calle Mayor", "Gran Vía", "Calle de Alcalá", "Paseo del Prado", "Calle Real"],
                ["+346", "+347"],
                8
            ),
        };
}
