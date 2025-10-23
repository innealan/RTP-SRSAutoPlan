//NOTICE: © 2022 The Regents of the University of Michigan
//The Chuck Mayo Lab - https://medicine.umich.edu/dept/radonc/research/research-laboratories/physics-laboratories 
//The software is solely for non-commercial, non-clinical research and education use in support of the publication.
//It is a decision support tool and not a surrogate for professional clinical guidance and oversight.
//The software calls APIs that are owned by Varian Medical Systems, Inc. (referred to here as Varian),
//and you should be aware you will need to obtain an API license from Varian in order to be able to use those APIs.
//Extending the [No Liability] aspect of these terms, you agree that as far as the law allows,
//Varian and Michigan will not be liable to you for any damages arising out of these terms or the use or nature of the software,
//under any kind of legal claim, and by using the software, you agree to indemnify the licensor and Varian in the event that the
//licensor or Varian is joined in any lawsuit alleging injury or death or any other type of damage (e.g., intellectual property infringement)
//arising out of the dissemination or use of the software.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using VMS.TPS.Common.Model.API;

namespace AutoPlan_VMs
{
    public class SmartSearch
    {
        private const int MaximumResults = 20;

        private readonly IEnumerable<PatientSummary> _patients;

        public SmartSearch(IEnumerable<PatientSummary> patients)
        {
            _patients = patients;
        }

        public IEnumerable<PatientSummary> GetMatches(string searchText)
        {
            return !string.IsNullOrEmpty(searchText)
                ? _patients
                    .Where(p => IsMatch(p, searchText))
                    .OrderByDescending(p => p.CreationDateTime)
                    .Take(MaximumResults)
                : new PatientSummary[0];
        }

        private bool IsMatch(PatientSummary p, string searchText)
        {
            var searchTerms = GetSearchTerms(searchText);

            if (searchTerms.Length == 0)         // Nothing typed
            {
                return false;
            }
            else if (searchTerms.Length == 1)    // One word
            {
                return IsMatch(p.Id, searchTerms[0]) ||
                       IsMatch(p.LastName, searchTerms[0]) ||
                       IsMatch(p.FirstName, searchTerms[0]);
            }
            else                                 // Two or more words
            {
                return IsMatchWithLastThenFirstName(p, searchTerms) ||
                       IsMatchWithFirstThenLastName(p, searchTerms);
            }
        }

        private string[] GetSearchTerms(string searchText)
        {
            // Split by whitespace and remove any separators
            return searchText.Split().Select(t => t.Trim(',', ';')).ToArray();
        }

        private bool IsMatch(string actual, string candidate)
        {
            return actual.ToUpper().Contains(candidate.ToUpper());
        }

        private bool IsMatchWithLastThenFirstName(PatientSummary p, string[] searchTerms)
        {
            return IsMatch(p.LastName, searchTerms[0]) && IsMatch(p.FirstName, searchTerms[1]);
        }

        private bool IsMatchWithFirstThenLastName(PatientSummary p, string[] searchTerms)
        {
            return IsMatch(p.FirstName, searchTerms[0]) && IsMatch(p.LastName, searchTerms[1]);
        }
    }
}

