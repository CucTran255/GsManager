using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions; 

namespace GsHoangAnh.Site
{
    public static class StringExtensions
    {
        /// <summary>
        /// Like Substring
        /// </summary>
        public static string Excerpt(this string input, int Length, string MorText = "...")
        {
            if (string.IsNullOrWhiteSpace(input)) return string.Empty;

            if (input.Length > Length)
            {
                input = input.Remove(Length) + MorText;
            }

            return input;
        }

        /// <summary>
        /// Convert String To Alphanumeric String
        /// </summary>
        public static string Sanitize(this string input, string joinstr = "-")
        {
            if (string.IsNullOrWhiteSpace(input)) return string.Empty;

            Regex regex = new Regex("\\p{IsCombiningDiacriticalMarks}+");
            string temp = input.ToString().Normalize(NormalizationForm.FormD);

            temp = regex.Replace(temp, string.Empty).Replace('\u0111', 'd').Replace('\u0110', 'D').Trim();

            regex = new Regex(@" |\.|,");

            temp = regex.Replace(temp, joinstr);

            if (!string.IsNullOrEmpty(joinstr))
            {
                temp = temp.Replace(joinstr + joinstr, joinstr);
            }

            temp = temp.Replace("--", "-").Replace("__", "_").ToLower();

            regex = new Regex(@"[^a-z0-9-_ ]");

            return regex.Replace(temp, string.Empty);
        }

        /// <summary>
        /// Convert String To Unsign String
        /// </summary>
        public static string ToUnsign(this string input, bool alphaNumericOnly = true)
        {
            if (string.IsNullOrWhiteSpace(input)) return string.Empty;

            Regex regex = new Regex("\\p{IsCombiningDiacriticalMarks}+");
            string temp = input.ToString().Normalize(NormalizationForm.FormD);

            temp = regex.Replace(temp, string.Empty).Replace('\u0111', 'd').Replace('\u0110', 'D').Trim();

            temp = temp.Replace("  ", " ");

            if (alphaNumericOnly)
            {
                regex = new Regex(@"[^a-zA-Z0-9 ]");

                return regex.Replace(temp, string.Empty);
            }

            return temp;
        }

        public static string UpperFirstLetter(this string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return string.Empty;

            if (input.Length == 1) return input.ToUpper();

            return input[0].ToString().ToUpper() + input.Substring(1);
        }

        public static string LowerFirstLetter(this string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return string.Empty;

            if (input.Length == 1) return input.ToLower();

            return input[0].ToString().ToLower() + input.Substring(1);
        }

        public static string AddWhiteSpace(this string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return string.Empty;

            return System.Text.RegularExpressions.Regex.Replace(input, "([^A-Z])([A-Z])", "$1 $2");
        }

        public static string RegReplace(this string input, string pattern, string replacement)
        {
            return Regex.Replace(input, pattern, replacement);
        }

        public static string NormalizePhoneNumber(this string input)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                return null;
            }

            var list = new string[] {input};
            if (input.Length > 16)
            {
                list = input.Split(new[] {',', ';'}, StringSplitOptions.RemoveEmptyEntries);
            }

            list = list.Select(phone =>
            {
                phone = Regex.Replace(phone, @"[^\d\+]", "");
                if (!phone.StartsWith("0") && !phone.StartsWith("+"))
                {
                    phone = "0" + phone;
                }

                phone = FormatPhoneNumber(phone);
                return phone;
            }).ToArray();

            return string.Join(", ", list);
        }

        public static string FormatPhoneNumber(this string phone)
        {
            if (String.IsNullOrWhiteSpace(phone))
            {
                return null;
            }

            //phone = Regex.Replace (phone, @"^084", "0");
            phone = Regex.Replace(phone, @"^84", "0");
            phone = Regex.Replace(phone, @"^\+84", "0");
            phone = Regex.Replace(phone, @"^0120", "070");
            phone = Regex.Replace(phone, @"^0121", "079");
            phone = Regex.Replace(phone, @"^0122", "077");
            phone = Regex.Replace(phone, @"^0126", "076");
            phone = Regex.Replace(phone, @"^0128", "078");
            phone = Regex.Replace(phone, @"^0123", "083");
            phone = Regex.Replace(phone, @"^0124", "084");
            phone = Regex.Replace(phone, @"^0125", "085");
            phone = Regex.Replace(phone, @"^0127", "081");
            phone = Regex.Replace(phone, @"^0129", "082");
            phone = Regex.Replace(phone, @"^0162", "032");
            phone = Regex.Replace(phone, @"^0163", "033");
            phone = Regex.Replace(phone, @"^0164", "034");
            phone = Regex.Replace(phone, @"^0165", "035");
            phone = Regex.Replace(phone, @"^0166", "036");
            phone = Regex.Replace(phone, @"^0167", "037");
            phone = Regex.Replace(phone, @"^0168", "038");
            phone = Regex.Replace(phone, @"^0169", "039");
            phone = Regex.Replace(phone, @"^0186", "056");
            phone = Regex.Replace(phone, @"^0188", "058");
            phone = Regex.Replace(phone, @"^0199", "059");
            return phone;
        }

        public static string NormalizeName(this string input)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                return null;
            }

            input = input.Trim().ToLower();
            input = Regex.Replace(input, @"\s+", " ");
            input = Regex.Replace(input, @"(\b|$)(\w)",
                match => { return match.Groups[1].Value + match.Groups[2].Value.ToUpper(); });

            return input.Normalize();
        }

        public static void SplitName(this string fullName, out string firstName, out string lastName)
        {
            firstName = null;
            lastName = null;

            if (!string.IsNullOrWhiteSpace(fullName))
            {
                fullName = fullName.NormalizeName();

                var lastSpaceInex = fullName.LastIndexOf(" ");
                if (lastSpaceInex > 0)
                {
                    var words = fullName.Split(new[] {' '}, StringSplitOptions.RemoveEmptyEntries).ToList();
                    lastName = words.First();
                    firstName = words.Last();
                    words.RemoveAt(words.Count - 1);
                    words.RemoveAt(0);
                    var middle = string.Join(" ", words);
                    if (!string.IsNullOrWhiteSpace(middle))
                    {
                        lastName = lastName + " " + middle;
                    }
                }
                else
                {
                    lastName = "_";
                    firstName = fullName;
                }
            }
        }

        public static string NormalizeEmail(this string input)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                return null;
            }

            return input.Trim().ToLower();
        }

        public static NameFormat NameFormat(string fullName)
        {
            var formated = new NameFormat();
            if (!string.IsNullOrWhiteSpace(fullName))
            {
                fullName.SplitName(out var first, out var last);
                formated.FirstName = first;
                formated.LastName = last;
            }

            return formated;
        }
    }

    public class NameFormat
    {
        public string FirstName { get; set; }
        public string LastName { get; set; }
    }
}