using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace GestionPedagogique.Services
{
    /// <summary>
    /// Fabrique un classeur Excel (.xlsx) sans bibliothèque externe : un fichier .xlsx est une archive ZIP
    /// qui contient quelques fichiers XML. La première ligne sert d'en-tête (en gras, figée, avec filtre).
    /// </summary>
    public static class ExcelWriter
    {
        public const string TypeMime = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        public static byte[] Creer(string nomFeuille, IList<string[]> lignes)
        {
            string feuille = NomFeuilleValide(nomFeuille);
            int nbColonnes = lignes.Count == 0 ? 1 : lignes.Max(l => l.Length);
            int nbLignes = Math.Max(1, lignes.Count);
            string derniere = Reference(nbColonnes - 1, nbLignes);
            string colonneFin = Reference(nbColonnes - 1, 1).TrimEnd('1'); // lettres de la dernière colonne

            using (var memoire = new MemoryStream())
            {
                using (var zip = new ZipArchive(memoire, ZipArchiveMode.Create, true))
                {
                    Ecrire(zip, "[Content_Types].xml",
                        "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                        "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
                        "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
                        "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
                        "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>" +
                        "<Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>" +
                        "<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>" +
                        "</Types>");

                    Ecrire(zip, "_rels/.rels",
                        "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                        "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                        "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/>" +
                        "</Relationships>");

                    Ecrire(zip, "xl/workbook.xml",
                        "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                        "<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">" +
                        "<sheets><sheet name=\"" + Echapper(feuille) + "\" sheetId=\"1\" r:id=\"rId1\"/></sheets>" +
                        "<definedNames><definedName name=\"_xlnm._FilterDatabase\" localSheetId=\"0\" hidden=\"1\">'" + Echapper(feuille.Replace("'", "''")) + "'!$A$1:$" + colonneFin + "$" + nbLignes + "</definedName></definedNames>" +
                        "</workbook>");

                    Ecrire(zip, "xl/_rels/workbook.xml.rels",
                        "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                        "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                        "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/>" +
                        "<Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/>" +
                        "</Relationships>");

                    // Deux styles : 0 = normal, 1 = en-tête (gras, texte blanc sur fond bleu).
                    Ecrire(zip, "xl/styles.xml",
                        "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                        "<styleSheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">" +
                        "<fonts count=\"2\"><font><sz val=\"11\"/><name val=\"Calibri\"/></font>" +
                        "<font><b/><sz val=\"11\"/><color rgb=\"FFFFFFFF\"/><name val=\"Calibri\"/></font></fonts>" +
                        "<fills count=\"3\"><fill><patternFill patternType=\"none\"/></fill><fill><patternFill patternType=\"gray125\"/></fill>" +
                        "<fill><patternFill patternType=\"solid\"><fgColor rgb=\"FF1F3A8A\"/><bgColor indexed=\"64\"/></patternFill></fill></fills>" +
                        "<borders count=\"1\"><border><left/><right/><top/><bottom/><diagonal/></border></borders>" +
                        "<cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs>" +
                        "<cellXfs count=\"2\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"/>" +
                        "<xf numFmtId=\"0\" fontId=\"1\" fillId=\"2\" borderId=\"0\" xfId=\"0\" applyFont=\"1\" applyFill=\"1\"/></cellXfs>" +
                        "<cellStyles count=\"1\"><cellStyle name=\"Normal\" xfId=\"0\" builtinId=\"0\"/></cellStyles>" +
                        "</styleSheet>");

                    Ecrire(zip, "xl/worksheets/sheet1.xml", Feuille(lignes, nbColonnes, derniere));
                }
                return memoire.ToArray();
            }
        }

        private static string Feuille(IList<string[]> lignes, int nbColonnes, string derniere)
        {
            var sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
            sb.Append("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">");
            sb.Append("<dimension ref=\"A1:" + derniere + "\"/>");
            sb.Append("<sheetViews><sheetView workbookViewId=\"0\"><pane ySplit=\"1\" topLeftCell=\"A2\" activePane=\"bottomLeft\" state=\"frozen\"/>" +
                      "<selection pane=\"bottomLeft\" activeCell=\"A2\" sqref=\"A2\"/></sheetView></sheetViews>");
            sb.Append("<sheetFormatPr defaultRowHeight=\"15\"/>");

            // Largeur de chaque colonne : la plus longue valeur (limitée), au moins 8 caractères.
            sb.Append("<cols>");
            for (int c = 0; c < nbColonnes; c++)
            {
                int largeur = 8;
                foreach (string[] l in lignes)
                {
                    if (c < l.Length && l[c] != null) largeur = Math.Max(largeur, Math.Min(60, l[c].Length));
                }
                sb.Append("<col min=\"" + (c + 1) + "\" max=\"" + (c + 1) + "\" width=\"" + (largeur + 3) + "\" customWidth=\"1\"/>");
            }
            sb.Append("</cols>");

            sb.Append("<sheetData>");
            for (int r = 0; r < lignes.Count; r++)
            {
                sb.Append("<row r=\"" + (r + 1) + "\">");
                string[] ligne = lignes[r];
                for (int c = 0; c < ligne.Length; c++)
                {
                    string valeur = ligne[c] ?? "";
                    string refCell = Reference(c, r + 1);
                    if (r == 0)
                    {
                        sb.Append("<c r=\"" + refCell + "\" s=\"1\" t=\"inlineStr\"><is><t xml:space=\"preserve\">" + Echapper(valeur) + "</t></is></c>");
                    }
                    else if (EstNombre(valeur))
                    {
                        sb.Append("<c r=\"" + refCell + "\"><v>" + valeur + "</v></c>");
                    }
                    else if (valeur.Length > 0)
                    {
                        sb.Append("<c r=\"" + refCell + "\" t=\"inlineStr\"><is><t xml:space=\"preserve\">" + Echapper(valeur) + "</t></is></c>");
                    }
                }
                sb.Append("</row>");
            }
            sb.Append("</sheetData>");
            sb.Append("<autoFilter ref=\"A1:" + derniere + "\"/>");
            sb.Append("<pageMargins left=\"0.7\" right=\"0.7\" top=\"0.75\" bottom=\"0.75\" header=\"0.3\" footer=\"0.3\"/>");
            sb.Append("</worksheet>");
            return sb.ToString();
        }

        // Un nombre entier court (sans zéro au début) est stocké comme nombre ; le reste (téléphone, code...) reste du texte.
        private static bool EstNombre(string v)
        {
            if (string.IsNullOrEmpty(v) || v.Length > 9) return false;
            if (v.Length > 1 && v[0] == '0') return false;
            foreach (char c in v) if (c < '0' || c > '9') return false;
            return true;
        }

        /// <summary>Colonne 0 = A, 25 = Z, 26 = AA... suivie du numéro de ligne.</summary>
        public static string Reference(int colonne, int ligne)
        {
            string lettres = "";
            int n = colonne + 1;
            while (n > 0)
            {
                int reste = (n - 1) % 26;
                lettres = (char)('A' + reste) + lettres;
                n = (n - 1) / 26;
            }
            return lettres + ligne;
        }

        private static string NomFeuilleValide(string nom)
        {
            string propre = new string((nom ?? "Feuille").Where(c => "[]:*?/\\".IndexOf(c) < 0).ToArray()).Trim();
            if (propre.Length == 0) propre = "Feuille";
            return propre.Length > 31 ? propre.Substring(0, 31) : propre;
        }

        // Échappe le XML et retire les caractères de contrôle que le format interdit.
        private static string Echapper(string texte)
        {
            var sb = new StringBuilder(texte.Length + 8);
            foreach (char c in texte)
            {
                if (c == '&') sb.Append("&amp;");
                else if (c == '<') sb.Append("&lt;");
                else if (c == '>') sb.Append("&gt;");
                else if (c == '"') sb.Append("&quot;");
                else if (c < 32 && c != '\t' && c != '\n' && c != '\r') continue;
                else sb.Append(c);
            }
            return sb.ToString();
        }

        private static void Ecrire(ZipArchive zip, string chemin, string contenu)
        {
            ZipArchiveEntry entree = zip.CreateEntry(chemin, CompressionLevel.Optimal);
            using (var flux = new StreamWriter(entree.Open(), new UTF8Encoding(false)))
            {
                flux.Write(contenu);
            }
        }
    }
}
