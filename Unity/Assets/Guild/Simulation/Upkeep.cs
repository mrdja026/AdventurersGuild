using System;
using System.Collections.Generic;
using System.IO;

namespace Guild.Simulation
{
    // One dated cost breakdown. Cash paid may be lower, with the difference carried forward.
    public readonly struct UpkeepBill
    {
        internal int Members { get; }
        internal int Shifts { get; }
        public int Wages => Members * Prototype.DailyWage;
        public int Shares { get; }
        public int Meals => Members * Prototype.Meal;
        public int Lodging => Members * Prototype.Lodging;
        public int Repairs => Shifts * Prototype.Repair;
        public int Hall => Prototype.Hall;
        public int Total => Wages + Shares + Meals + Lodging + Repairs + Hall;

        internal UpkeepBill(int members, int shifts, int shares)
        {
            Members = members;
            Shifts = shifts;
            Shares = shares;
        }
    }

    public sealed partial class GuildWeek
    {
        private readonly List<UpkeepBill> bills = new List<UpkeepBill>();
        public IReadOnlyList<UpkeepBill> Bills { get; }
        public int UnpaidBills { get; private set; }
        public int Arrears
        {
            get
            {
                int amount = UnpaidBills;
                foreach (var hero in heroes) amount += hero.Owed;
                return amount;
            }
        }

        // Only completed shifts accrue a share and repairs, including the night shift.
        public UpkeepBill DueToday
        {
            get
            {
                int shifts = 0, shares = 0;
                foreach (var hero in heroes)
                {
                    if (hero.TodayGross == 0) continue;
                    shifts++;
                    shares += Prototype.WorkShare(hero.TodayGross,Rules["share"]);
                }
                return new UpkeepBill(heroes.Count, shifts, shares);
            }
        }

        public int Tonight => DueToday.Total;
        public int AvailableCopper => Math.Max(0, Spendable - Prototype.DailyWage - Prototype.Meal - Prototype.Lodging);
        public bool CanAfford(Candidate candidate) =>
            candidate != null && Arrears == 0 && AvailableCopper >= candidate.Cost;

        private void SettleUpkeep()
        {
            // Old debts get first claim on each block's receipts, before any new costs.
            if (Copper > 0 && Arrears > 0) PayOutstanding(Activity.Repayment);
            if (Block % 4 != 3) return;
            var bill = DueToday;
            bills.Add(bill);
            foreach (var hero in heroes)
            {
                hero.Owed += hero.PayDue;
                hero.TodayGross = 0;
            }
            UnpaidBills += bill.Meals + bill.Lodging + bill.Repairs + bill.Hall;
            PayOutstanding(Activity.Upkeep);
            foreach (var hero in heroes)
                if (hero.Owed > 0) hero.AdjustMorale(Prototype.MissedWageMorale);
        }

        private void PayOutstanding(Activity reason)
        {
            // Pay wages in stable roster order before suppliers.
            int before = Copper;
            foreach (var hero in heroes)
            {
                int paid = Math.Min(Copper, hero.Owed);
                Copper -= paid;
                hero.Owed -= paid;
                hero.Pocket += paid;
            }
            int billsPaid = Math.Min(Copper, UnpaidBills);
            Copper -= billsPaid;
            UnpaidBills -= billsPaid;
            ledger.Add(new Entry(Block, null, reason, false, Copper - before, 0, 0, 0, 0));
        }

        internal void WriteUpkeep(BinaryWriter w)
        {
            w.Write(UnpaidBills);
            foreach (var hero in heroes)
            {
                w.Write(hero.TodayGross);
                w.Write(hero.Owed);
                w.Write(hero.Pocket);
            }
            w.Write(bills.Count);
            foreach (var bill in bills)
            {
                w.Write(bill.Members);
                w.Write(bill.Shifts);
                w.Write(bill.Shares);
            }
        }

        internal void ReadUpkeep(BinaryReader r)
        {
            int Amount()
            {
                int value = r.ReadInt32();
                if (value < 0) throw new InvalidDataException("Negative upkeep amount.");
                return value;
            }
            UnpaidBills = Amount();
            foreach (var hero in heroes)
            {
                hero.TodayGross = Amount();
                hero.Owed = Amount();
                hero.Pocket = Amount();
            }
            int days = Amount();
            if (days != Block / 4) throw new InvalidDataException("Missing nightly bills.");
            for (int i = 0; i < days; i++)
            {
                var bill = new UpkeepBill(Amount(), Amount(), Amount());
                if (bill.Members > heroes.Count || bill.Shifts > bill.Members)
                    throw new InvalidDataException("Invalid nightly bill.");
                bills.Add(bill);
            }
        }
    }
}
