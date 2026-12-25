using System.Collections.Generic;
using UnityEngine;

namespace EnigmaSnake
{
    /// <summary>Texts in Italian when the phone is in Italian, otherwise in English.</summary>
    public static class Loc
    {
        public static bool Italian = Application.systemLanguage == SystemLanguage.Italian;

        private static readonly Dictionary<string, string[]> Texts = new Dictionary<string, string[]>
        {
            { "play", new[] { "Play", "Gioca" } },
            { "continue", new[] { "Continue", "Continua" } },
            { "levels", new[] { "Levels", "Livelli" } },
            { "daily", new[] { "Puzzle of the day", "Enigma del giorno" } },
            { "settings", new[] { "Settings", "Impostazioni" } },
            { "pause", new[] { "Pause", "Pausa" } },
            { "resume", new[] { "Resume", "Riprendi" } },
            { "restart", new[] { "Restart", "Ricomincia" } },
            { "exit_level", new[] { "Leave the level", "Esci dal livello" } },
            { "music", new[] { "Music", "Musica" } },
            { "sounds", new[] { "Sounds", "Suoni" } },
            { "pad", new[] { "On-screen arrows", "Frecce sullo schermo" } },
            { "on", new[] { "On", "Sì" } },
            { "off", new[] { "Off", "No" } },
            { "reset", new[] { "Erase progress", "Cancella i progressi" } },
            { "reset_ask", new[] { "Erase all solved levels, stars and hints? This cannot be undone.", "Cancellare livelli risolti, stelle e aiuti? Non si può annullare." } },
            { "yes", new[] { "Erase", "Cancella" } },
            { "no", new[] { "Keep", "Tieni" } },
            { "ok", new[] { "Got it", "Ho capito" } },
            { "close", new[] { "Close", "Chiudi" } },
            { "next", new[] { "Next", "Avanti" } },
            { "again", new[] { "Again", "Rigioca" } },
            { "moves", new[] { "Moves {0}", "Mosse {0}" } },
            { "goal", new[] { "Goal {0}", "Obiettivo {0}" } },
            { "level", new[] { "Level {0}", "Livello {0}" } },
            { "solved", new[] { "Solved!", "Risolto!" } },
            { "perfect", new[] { "Perfect!", "Perfetto!" } },
            { "result", new[] { "{0} moves. The fewest possible: {1}.", "{0} mosse. Il minimo possibile: {1}." } },
            { "hint_won", new[] { "+1 hint", "+1 aiuto" } },
            { "world_open", new[] { "New world open: {0}", "Nuovo mondo aperto: {0}" } },
            { "world_locked", new[] { "Solve {0} levels of the previous world to open it.", "Risolvi {0} livelli del mondo precedente per aprirlo." } },
            { "solved_count", new[] { "Solved {0} of {1}   Stars {2} of {3}", "Risolti {0} di {1}   Stelle {2} di {3}" } },
            { "died", new[] { "Ouch! That move does not count.", "Ahi! Questa mossa non conta." } },
            { "dead_end", new[] { "Dead end: back {0} moves. This help was free.", "Vicolo cieco: indietro di {0} mosse. Questo aiuto era gratis." } },
            { "hint_follow", new[] { "Follow the arrow for the next {0} moves.", "Segui la freccia per le prossime {0} mosse." } },
            { "no_hints", new[] { "No hints left. Earn one with 3 stars in a level or with a puzzle of the day.", "Aiuti finiti. Ne ottieni uno con 3 stelle in un livello o con un enigma del giorno." } },
            { "streak", new[] { "Days in a row: {0}", "Giorni di fila: {0}" } },
            { "daily_text", new[] { "A new puzzle every day, even offline. You can also catch up on the last week.", "Un enigma nuovo ogni giorno, anche senza rete. Puoi recuperare l'ultima settimana." } },
            { "today", new[] { "Today", "Oggi" } },
            { "ending_title", new[] { "Every enigma solved!", "Tutti gli enigmi risolti!" } },
            { "ending", new[] { "The snake is home, and it is much longer than when it left.\n\nStars: {0} of {1}\n\nThe puzzle of the day is waiting for you.", "Il serpente è a casa, ed è molto più lungo di quando è partito.\n\nStelle: {0} su {1}\n\nL'enigma del giorno ti aspetta." } },
            { "about", new[] { "No ads, no account, no network.", "Niente pubblicità, account o rete." } },

            { "world1", new[] { "Meadow", "Prato" } },
            { "world2", new[] { "Thorns", "Spine" } },
            { "world3", new[] { "Warehouse", "Magazzino" } },
            { "world4", new[] { "Sour orchard", "Frutteto aspro" } },
            { "world5", new[] { "Ruins", "Rovine" } },
            { "world6", new[] { "Mechanism", "Meccanismo" } },
            { "world7", new[] { "Orbit", "Orbita" } },
            { "world8", new[] { "Enigma", "Enigma" } },

            { "tip_move", new[] { "Swipe to move one step. Keep the finger down and go on for more steps. Bring the head to the portal.", "Scorri il dito per muoverti di un passo. Tienilo giù e continua per fare altri passi. Porta la testa nel portale." } },
            { "tip_fruit", new[] { "The portal opens when all the fruit is eaten. Each fruit makes the snake longer. The snake falls when nothing holds it: a longer body reaches further.", "Il portale si apre quando hai mangiato tutta la frutta. Ogni frutto allunga il serpente. Se niente lo regge, il serpente cade: più è lungo, più lontano arriva." } },
            { "tip_undo", new[] { "Undo is free and has no limit. The bulb shows the way, and tells you if you are in a dead end.", "Annullare è gratis e senza limiti. La lampadina mostra la strada, e ti dice se sei in un vicolo cieco." } },
            { "tip_spike", new[] { "Thorns: the head cannot enter them, and falling on them hurts.", "Spine: la testa non può entrarci, e caderci sopra fa male." } },
            { "tip_crate", new[] { "Crates can be pushed, one at a time. They fall, they hold the snake, and they can cover thorns.", "Le casse si spingono, una alla volta. Cadono, reggono il serpente e possono coprire le spine." } },
            { "tip_sour", new[] { "A sour berry makes the snake one step shorter. You do not have to eat it, but it may be in the way.", "Una bacca aspra accorcia il serpente di un pezzo. Non sei obbligato a mangiarla, ma può essere sulla strada." } },
            { "tip_brick", new[] { "Cracked bricks hold you once: they crumble when you leave them.", "I mattoni crepati reggono una volta sola: si sbriciolano quando li lasci." } },
            { "tip_gate", new[] { "Gates are open only while something presses a plate: the snake or a crate.", "I cancelli sono aperti solo mentre qualcosa preme una piastra: il serpente o una cassa." } },
            { "tip_orb", new[] { "The orb turns gravity upside down each time the head enters it. The arrow at the top shows where things fall.", "La sfera capovolge la gravità ogni volta che la testa ci entra. La freccia in alto mostra da che parte si cade." } }
        };

        public static string T(string key)
        {
            string[] t;
            return Texts.TryGetValue(key, out t) ? t[Italian ? 1 : 0] : key;
        }

        public static string F(string key, params object[] args) { return string.Format(T(key), args); }
    }
}
