using System;

namespace ParkPay
{
    // A preview only. Never use the browser's amount or end date for settlement.
    public sealed class MonthlyQuote
    {
        public decimal Amount {get; private set;}
        public DateTime Through {get; private set;}
        public int Months {get; private set;}

        public static MonthlyQuote Preview(int type,int duty,decimal rate,DateTime existingEnd,int months)
        {
            if(type!=1 || duty!=0 || rate<=0 || decimal.Round(rate,2)!=rate)
                throw new InvalidOperationException("当前卡片不符合月卡续费条件");
            if(months<1 || months>12) throw new ArgumentOutOfRangeException("months");
            return new MonthlyQuote {Months=months,Amount=rate*months,Through=existingEnd.AddMonths(months)};
        }
    }
}
