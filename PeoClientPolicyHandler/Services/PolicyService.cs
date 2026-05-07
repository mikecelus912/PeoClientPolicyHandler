using Microsoft.EntityFrameworkCore;
using PeoClientPolicyHandler.Data;
using PeoClientPolicyHandler.Models;

namespace PeoClientPolicyHandler.Services
{
    // ── Search result row ─────────────────────────────────────────────────────
    public class PolicySearchResultVm
    {
        public Policy Policy { get; set; } = new();
        /// <summary>"Master" | "Client" | "Single-PEO" | null</summary>
        public string? PeoRole { get; set; }
        /// <summary>Leasing code resolved via precedence rules.</summary>
        public int? EffectiveLeasingCode { get; set; }
        /// <summary>Master policy number when this row is a Client.</summary>
        public string? MasterPolicyNumber { get; set; }
    }

    // ── PEO structure dashboard VM ────────────────────────────────────────────
    public class PeoStructureVm
    {
        public PeoMaster Master { get; set; } = new();
        public Policy MasterPolicy { get; set; } = new();
        public List<PeoClientRowVm> Clients { get; set; } = new();
    }

    public class PeoClientRowVm
    {
        public PeoDetail Detail { get; set; } = new();
        public Policy ClientPolicy { get; set; } = new();
    }

    /// <summary>
    /// View model returned for the Policy Detail page.
    /// Contains both raw data and derived flags used by the UI.
    /// </summary>
    public class PolicyDetailVm
    {
        public Policy Policy { get; set; } = new();

        /// <summary>
        /// True when this policy exists in PEO_MASTER or PEO_DETAIL.
        /// When true, General tab Leasing Code is read-only and Name/Location P/C flags
        /// are read-only (managed by the PEO Client Management flow).
        /// </summary>
        public bool IsManagedByPeoEngine { get; set; }

        /// <summary>
        /// "Master" | "Client" | null (single-policy PEO/Client or no PEO involvement).
        /// </summary>
        public string? PeoRole { get; set; }

        /// <summary>
        /// Populated when IsManagedByPeoEngine == true.
        /// Shows where the Leasing Code actually lives.
        /// </summary>
        public PeoMaster? PeoMaster { get; set; }
        public PeoDetail? PeoDetail { get; set; }

        /// <summary>Named Insured / Location rows for the Name/Location tab.</summary>
        public List<TransactionWclocnam> Wclocnams { get; set; } = new();
    }

    public class PolicyService
    {
        private readonly InsuredDbContext _db;

        public PolicyService(InsuredDbContext db) => _db = db;

        // ── Search ──────────────────────────────────────────────────────────

        public async Task<List<PolicySearchResultVm>> SearchPoliciesAsync(
            string? policyNumber, string? holder)
        {
            var q = _db.Policies.AsQueryable();

            if (!string.IsNullOrWhiteSpace(policyNumber))
                q = q.Where(p => p.PolicyNumber.Contains(policyNumber));

            if (!string.IsNullOrWhiteSpace(holder))
                q = q.Where(p => p.PolicyHolder.Contains(holder));

            var policies = await q.OrderBy(p => p.PolicyNumber).ToListAsync();

            // Pull PEO_MASTER and PEO_DETAIL in two bulk queries (avoids N+1)
            var allPolicyNumbers = policies.Select(p => p.PolicyNumber).ToList();

            var masters = await _db.PeoMasters
                .Where(m => allPolicyNumbers.Contains(m.MasterPolicy))
                .ToListAsync();

            var details = await _db.PeoDetails
                .Where(d => allPolicyNumbers.Contains(d.ClientPolicy))
                .ToListAsync();

            var masterSet  = masters.ToDictionary(m => m.MasterPolicy);
            var detailDict = details.ToDictionary(d => d.ClientPolicy);

            // Resolve PEO flags for single-policy structures (LocType = P rows)
            var pFlagPolicies = await _db.TransactionWclocnams
                .Where(w => allPolicyNumbers.Contains(w.PolicyNumber) && w.LocType == "P")
                .Select(w => w.PolicyNumber)
                .Distinct()
                .ToListAsync();

            var results = new List<PolicySearchResultVm>();
            foreach (var p in policies)
            {
                string? role = null;
                string? masterPol = null;
                int? effectiveCode = p.EmpLeasingTypeCode;

                if (masterSet.TryGetValue(p.PolicyNumber, out var m))
                {
                    role = "Master";
                    effectiveCode = m.Rules;
                }
                else if (detailDict.TryGetValue(p.PolicyNumber, out var d))
                {
                    role = "Client";
                    masterPol = d.MasterPolicy;
                    effectiveCode = d.Rules;
                }
                else if (pFlagPolicies.Contains(p.PolicyNumber))
                {
                    role = "Single-PEO";
                }

                results.Add(new PolicySearchResultVm
                {
                    Policy = p,
                    PeoRole = role,
                    EffectiveLeasingCode = effectiveCode,
                    MasterPolicyNumber = masterPol
                });
            }
            return results;
        }

        // ── Detail ───────────────────────────────────────────────────────────

        public async Task<PolicyDetailVm?> GetPolicyDetailAsync(string policyNumber)
        {
            var policy = await _db.Policies.FindAsync(policyNumber);
            if (policy is null) return null;

            var vm = new PolicyDetailVm { Policy = policy };

            // Check PEO_MASTER (is this policy a master?)
            var peoMaster = await _db.PeoMasters
                .Include(m => m.Details)
                .FirstOrDefaultAsync(m => m.MasterPolicy == policyNumber);

            if (peoMaster is not null)
            {
                vm.IsManagedByPeoEngine = true;
                vm.PeoRole = "Master";
                vm.PeoMaster = peoMaster;
            }
            else
            {
                // Check PEO_DETAIL (is this policy a client?)
                var peoDetail = await _db.PeoDetails
                    .Include(d => d.PeoMaster)
                    .FirstOrDefaultAsync(d => d.ClientPolicy == policyNumber);

                if (peoDetail is not null)
                {
                    vm.IsManagedByPeoEngine = true;
                    vm.PeoRole = "Client";
                    vm.PeoDetail = peoDetail;
                    vm.PeoMaster = peoDetail.PeoMaster;
                }
            }

            // Named Insureds / Locations with PEO flags
            vm.Wclocnams = await _db.TransactionWclocnams
                .Include(w => w.PeoFlag)
                .Where(w => w.PolicyNumber == policyNumber)
                .OrderBy(w => w.Loctypenum)
                .ToListAsync();

            return vm;
        }

        // ── General Tab: update Leasing Type Code (single-policy only) ───────

        public async Task<(bool success, string message)> UpdateLeasingTypeCodeAsync(
            string policyNumber, byte code, string reason, string changedBy)
        {
            if (code < 1 || code > 8)
                return (false, "Leasing Type Code must be between 1 and 8.");

            if (string.IsNullOrWhiteSpace(reason))
                return (false, "A reason is required when changing the Leasing Type Code.");

            // Guard: never overwrite when managed by PEO engine
            bool isManagedByEngine =
                await _db.PeoMasters.AnyAsync(m => m.MasterPolicy == policyNumber) ||
                await _db.PeoDetails.AnyAsync(d => d.ClientPolicy == policyNumber);

            if (isManagedByEngine)
                return (false, "Leasing Type Code is managed by PEO Client Management. " +
                               "Use the existing EN transaction flow to change it.");

            var policy = await _db.Policies.FindAsync(policyNumber);
            if (policy is null) return (false, "Policy not found.");

            var oldCode = policy.EmpLeasingTypeCode;

            // Write transaction + policy update atomically
            await using var tx = await _db.Database.BeginTransactionAsync();
            try
            {
                _db.LeasingCodeTransactions.Add(new LeasingCodeTransaction
                {
                    PolicyNumber     = policyNumber,
                    ChangeSource     = "Single-PEO",
                    OldCode          = oldCode,
                    NewCode          = code,
                    Reason           = reason.Trim(),
                    ChangedBy        = changedBy,
                    ChangedDt        = DateTime.UtcNow,
                    PeoRoleSnapshot  = "Single-PEO"
                });

                policy.EmpLeasingTypeCode = code;

                await _db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }

            var oldLabel = oldCode.HasValue ? $"{oldCode} → " : "";
            return (true, $"Leasing Type Code updated. {oldLabel}{code} saved. Transaction recorded.");
        }

        // ── Name/Location Tab: upsert PEO_Name_Type (single-policy only) ────

        public async Task<(bool success, string message)> UpsertPeoNameTypeAsync(
            string policyNumber, string loctypenum, string peoNameType, string updatedBy)
        {
            if (peoNameType != "P" && peoNameType != "C")
                return (false, "PEO Name Type must be 'P' (PEO) or 'C' (Client).");

            bool isManagedByEngine =
                await _db.PeoMasters.AnyAsync(m => m.MasterPolicy == policyNumber) ||
                await _db.PeoDetails.AnyAsync(d => d.ClientPolicy == policyNumber);

            if (isManagedByEngine)
                return (false, "PEO Name Type is managed by PEO Client Management for this policy.");

            var existing = await _db.WclocnamPeoFlags
                .FirstOrDefaultAsync(f => f.PolicyNumber == policyNumber && f.Loctypenum == loctypenum);

            if (existing is null)
            {
                _db.WclocnamPeoFlags.Add(new WclocnamPeoFlag
                {
                    PolicyNumber = policyNumber,
                    Loctypenum = loctypenum,
                    PeoNameType = peoNameType,
                    CreatedBy = updatedBy,
                    CreatedDt = DateTime.UtcNow
                });
            }
            else
            {
                existing.PeoNameType = peoNameType;
                existing.UpdatedBy = updatedBy;
                existing.UpdatedDt = DateTime.UtcNow;
            }

            await _db.SaveChangesAsync();
            return (true, $"PEO Name Type set to '{peoNameType}' for {loctypenum}.");
        }

        public async Task<(bool success, string message)> DeletePeoNameTypeAsync(
            string policyNumber, string loctypenum)
        {
            bool isManagedByEngine =
                await _db.PeoMasters.AnyAsync(m => m.MasterPolicy == policyNumber) ||
                await _db.PeoDetails.AnyAsync(d => d.ClientPolicy == policyNumber);

            if (isManagedByEngine)
                return (false, "PEO Name Type is managed by PEO Client Management for this policy.");

            var flag = await _db.WclocnamPeoFlags
                .FirstOrDefaultAsync(f => f.PolicyNumber == policyNumber && f.Loctypenum == loctypenum);

            if (flag is null) return (false, "Flag not found.");

            _db.WclocnamPeoFlags.Remove(flag);
            await _db.SaveChangesAsync();
            return (true, "PEO Name Type removed.");
        }

        // ── Reporting helper: resolve effective Leasing Code ─────────────────

        /// <summary>
        /// Returns the effective Employee Leasing Type Code for WCPOLS/WCSTAT.
        /// Precedence: PEO_DETAIL.rules → PEO_MASTER.rules → Policy.EmpLeasingTypeCode.
        /// </summary>
        public async Task<int?> GetEffectiveLeasingCodeAsync(string policyNumber)
        {
            var detail = await _db.PeoDetails
                .FirstOrDefaultAsync(d => d.ClientPolicy == policyNumber);
            if (detail is not null) return detail.Rules;

            var master = await _db.PeoMasters
                .FirstOrDefaultAsync(m => m.MasterPolicy == policyNumber);
            if (master is not null) return master.Rules;

            var policy = await _db.Policies.FindAsync(policyNumber);
            return policy?.EmpLeasingTypeCode;
        }

        // ── PEO Management Dashboard ─────────────────────────────────────────

        /// <summary>
        /// Returns all PEO Master/Client structures with their full client lists.
        /// Used by the PEO Management dashboard page.
        /// </summary>
        public async Task<List<PeoStructureVm>> GetAllPeoStructuresAsync()
        {
            var masters = await _db.PeoMasters
                .Include(m => m.Details)
                .OrderBy(m => m.MasterPolicy)
                .ToListAsync();

            // Collect all relevant policy numbers in one query
            var allPolicyNumbers = masters
                .Select(m => m.MasterPolicy)
                .Concat(masters.SelectMany(m => m.Details.Select(d => d.ClientPolicy)))
                .Distinct()
                .ToList();

            var policies = await _db.Policies
                .Where(p => allPolicyNumbers.Contains(p.PolicyNumber))
                .ToDictionaryAsync(p => p.PolicyNumber);

            return masters.Select(m => new PeoStructureVm
            {
                Master = m,
                MasterPolicy = policies.GetValueOrDefault(m.MasterPolicy, new Policy { PolicyNumber = m.MasterPolicy }),
                Clients = m.Details
                    .OrderBy(d => d.ClientPolicy)
                    .Select(d => new PeoClientRowVm
                    {
                        Detail = d,
                        ClientPolicy = policies.GetValueOrDefault(d.ClientPolicy, new Policy { PolicyNumber = d.ClientPolicy })
                    }).ToList()
            }).ToList();
        }

        /// <summary>
        /// Returns all single-policy PEO/Client structures:
        /// policies that have LocType='P' rows but are NOT in PEO_MASTER or PEO_DETAIL.
        /// </summary>
        public async Task<List<PolicySearchResultVm>> GetSinglePeoPoliciesAsync()
        {
            // Policies already in the PEO engine
            var engineMasters = await _db.PeoMasters.Select(m => m.MasterPolicy).ToListAsync();
            var engineClients = await _db.PeoDetails.Select(d => d.ClientPolicy).ToListAsync();
            var enginePolicies = engineMasters.Concat(engineClients).Distinct().ToList();

            // Policies with at least one LocType='P' named insured
            var singlePeoPolicyNumbers = await _db.TransactionWclocnams
                .Where(w => w.LocType == "P" && !enginePolicies.Contains(w.PolicyNumber))
                .Select(w => w.PolicyNumber)
                .Distinct()
                .ToListAsync();

            var policies = await _db.Policies
                .Where(p => singlePeoPolicyNumbers.Contains(p.PolicyNumber))
                .OrderBy(p => p.PolicyNumber)
                .ToListAsync();

            return policies.Select(p => new PolicySearchResultVm
            {
                Policy = p,
                PeoRole = "Single-PEO",
                EffectiveLeasingCode = p.EmpLeasingTypeCode
            }).ToList();
        }

        /// <summary>
        /// Returns the leasing code change history for a specific policy,
        /// ordered most-recent first.
        /// </summary>
        public async Task<List<LeasingCodeTransaction>> GetLeasingCodeHistoryAsync(string policyNumber)
        {
            return await _db.LeasingCodeTransactions
                .Where(t => t.PolicyNumber == policyNumber)
                .OrderByDescending(t => t.ChangedDt)
                .ToListAsync();
        }

        /// <summary>
        /// Returns the PEO Relationships view model for a specific policy:
        /// its client list (if master) or its master info (if client).
        /// </summary>
        public async Task<PeoRelationshipsVm> GetPeoRelationshipsAsync(string policyNumber)
        {
            var vm = new PeoRelationshipsVm { PolicyNumber = policyNumber };

            // Master path
            var master = await _db.PeoMasters
                .Include(m => m.Details)
                .FirstOrDefaultAsync(m => m.MasterPolicy == policyNumber);

            if (master is not null)
            {
                vm.IsMaster = true;
                vm.PeoMaster = master;

                var clientNumbers = master.Details.Select(d => d.ClientPolicy).ToList();
                var clientPolicies = await _db.Policies
                    .Where(p => clientNumbers.Contains(p.PolicyNumber))
                    .ToDictionaryAsync(p => p.PolicyNumber);

                vm.Clients = master.Details
                    .OrderBy(d => d.ClientPolicy)
                    .Select(d => new PeoClientRowVm
                    {
                        Detail = d,
                        ClientPolicy = clientPolicies.GetValueOrDefault(d.ClientPolicy,
                            new Policy { PolicyNumber = d.ClientPolicy })
                    }).ToList();

                return vm;
            }

            // Client path
            var detail = await _db.PeoDetails
                .Include(d => d.PeoMaster)
                .FirstOrDefaultAsync(d => d.ClientPolicy == policyNumber);

            if (detail is not null)
            {
                vm.IsClient = true;
                vm.PeoDetail = detail;
                vm.PeoMaster = detail.PeoMaster;

                if (detail.PeoMaster is not null)
                {
                    vm.MasterPolicyRecord = await _db.Policies.FindAsync(detail.MasterPolicy);

                    // Load sibling clients for context
                    var siblings = await _db.PeoDetails
                        .Where(d => d.PeoId == detail.PeoId && d.ClientPolicy != policyNumber)
                        .ToListAsync();
                    var siblingNumbers = siblings.Select(s => s.ClientPolicy).ToList();
                    var siblingPolicies = await _db.Policies
                        .Where(p => siblingNumbers.Contains(p.PolicyNumber))
                        .ToDictionaryAsync(p => p.PolicyNumber);

                    vm.SiblingClients = siblings
                        .OrderBy(s => s.ClientPolicy)
                        .Select(s => new PeoClientRowVm
                        {
                            Detail = s,
                            ClientPolicy = siblingPolicies.GetValueOrDefault(s.ClientPolicy,
                                new Policy { PolicyNumber = s.ClientPolicy })
                        }).ToList();
                }
            }

            return vm;
        }
    }

    // ── PEO Relationships VM (used by the Relationships tab) ─────────────────
    public class PeoRelationshipsVm
    {
        public string PolicyNumber { get; set; } = string.Empty;
        public bool IsMaster { get; set; }
        public bool IsClient { get; set; }
        public PeoMaster? PeoMaster { get; set; }
        public PeoDetail? PeoDetail { get; set; }
        public Policy? MasterPolicyRecord { get; set; }
        public List<PeoClientRowVm> Clients { get; set; } = new();
        public List<PeoClientRowVm> SiblingClients { get; set; } = new();
    }
}
