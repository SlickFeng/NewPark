// 旧系统计费：协晟大厦（农行），区段计费与东雅轩有差异。
// 由旧部署 HaiTunDuoDuo.Controllers/Entity 反编译提取（tests/ParkPay.FeeChecks/ExtractFees.ps1），只保留 M_Card、M_FEE 实体和 getFee 系列方法，
// 方法体保持原样（DateTime.Now 换成传入的计费时间），以便金额与旧系统一致。不要手工改动计费逻辑；如需调整，先在 FeeChecks 中复现差异。
using System;
namespace ParkPay.LegacyFees.Xie {
	public class M_Card
	{
		public DateTime YUSHEDATE { get; set; }

		public decimal YUJIAOYUEFEI { get; set; }

		public string ID_SN { get; set; }

		public string ID_SUB1 { get; set; }

		public string ID_SUB2 { get; set; }

		public int ID_TYPE { get; set; }

		public string ID_FEE { get; set; }

		public string OWNER { get; set; }

		public string LICENCE { get; set; }

		public string SITE { get; set; }

		public string TEL { get; set; }

		public string DUTY { get; set; }

		public int IO { get; set; }

		public string IMAGE { get; set; }

		public string IMAGE2 { get; set; }

		public string INNTIME { get; set; }

		public string OUTTIME { get; set; }

		public string BEGINDATE { get; set; }

		public string ENDDATE { get; set; }

		public string LASTDATE { get; set; }

		public string vf_ChuZhi { get; set; }

		public string FREETIME { get; set; }

		public decimal FREEMONEY { get; set; }

		public string IMAGE4 { get; set; }
	}	public class M_FEE
	{
		private int _id_sn = 0;

		private int _id_type = 0;

		private string _name = "";

		private int _timedura1 = 0;

		private int _timeunit1 = 0;

		private decimal _fee_unit1 = default(decimal);

		private decimal _fee_max_1 = default(decimal);

		private int _timedura2 = 0;

		private int _timeunit2 = 0;

		private decimal _fee_unit2 = default(decimal);

		private decimal _fee_max_2 = default(decimal);

		private int _timedura3 = 0;

		private int _timeunit3 = 0;

		private decimal _fee_unit3 = default(decimal);

		private decimal _fee_max_3 = default(decimal);

		private int _timedura4 = 0;

		private int _timeunit4 = 0;

		private decimal _fee_unit4 = default(decimal);

		private decimal _fee_max_4 = default(decimal);

		private int _timedura5 = 0;

		private int _timeunit5 = 0;

		private decimal _fee_unit5 = default(decimal);

		private decimal _fee_max_5 = default(decimal);

		private int _freeinntime = 0;

		private int _freeouttime = 0;

		private decimal _fixedincome = default(decimal);

		private int _beginhour = 0;

		private int _beginminu = 0;

		private int _d1t1timelong = 0;

		private int _d1t1timeunit = 0;

		private float _d1t1feeunit = 0f;

		private float _d1t1feemax = 0f;

		private int _d1t2timelong = 0;

		private int _d1t2timeunit = 0;

		private float _d1t2feeunit = 0f;

		private float _d1t2feemax = 0f;

		private int _d1t3timelong = 0;

		private int _d1t3timeunit = 0;

		private float _d1t3feeunit = 0f;

		private float _d1t3feemax = 0f;

		private int _d1t4timelong = 0;

		private int _d1t4timeunit = 0;

		private float _d1t4feeunit = 0f;

		private float _d1t4feemax = 0f;

		private int _d1t5timelong = 0;

		private int _d1t5timeunit = 0;

		private float _d1t5feeunit = 0f;

		private float _d1t5feemax = 0f;

		private int _d2t1timelong = 0;

		private int _d2t1timeunit = 0;

		private float _d2t1feeunit = 0f;

		private float _d2t1feemax = 0f;

		private int _d2t2timelong = 0;

		private int _d2t2timeunit = 0;

		private float _d2t2feeunit = 0f;

		private float _d2t2feemax = 0f;

		private int _d2t3timelong = 0;

		private int _d2t3timeunit = 0;

		private float _d2t3feeunit = 0f;

		private float _d2t3feemax = 0f;

		private int _d2t4timelong = 0;

		private int _d2t4timeunit = 0;

		private float _d2t4feeunit = 0f;

		private float _d2t4feemax = 0f;

		private int _d2t5timelong = 0;

		private int _d2t5timeunit = 0;

		private float _d2t5feeunit = 0f;

		private float _d2t5feemax = 0f;

		private int _d3t1timelong = 0;

		private int _d3t1timeunit = 0;

		private float _d3t1feeunit = 0f;

		private float _d3t1feemax = 0f;

		private int _d3t2timelong = 0;

		private int _d3t2timeunit = 0;

		private float _d3t2feeunit = 0f;

		private float _d3t2feemax = 0f;

		private int _d3t3timelong = 0;

		private int _d3t3timeunit = 0;

		private float _d3t3feeunit = 0f;

		private float _d3t3feemax = 0f;

		private int _d3t4timelong = 0;

		private int _d3t4timeunit = 0;

		private float _d3t4feeunit = 0f;

		private float _d3t4feemax = 0f;

		private int _d3t5timelong = 0;

		private int _d3t5timeunit = 0;

		private float _d3t5feeunit = 0f;

		private float _d3t5feemax = 0f;

		private int _d4t1timelong = 0;

		private int _d4t1timeunit = 0;

		private float _d4t1feeunit = 0f;

		private float _d4t1feemax = 0f;

		private int _d4t2timelong = 0;

		private int _d4t2timeunit = 0;

		private float _d4t2feeunit = 0f;

		private float _d4t2feemax = 0f;

		private int _d4t3timelong = 0;

		private int _d4t3timeunit = 0;

		private float _d4t3feeunit = 0f;

		private float _d4t3feemax = 0f;

		private int _d4t4timelong = 0;

		private int _d4t4timeunit = 0;

		private float _d4t4feeunit = 0f;

		private float _d4t4feemax = 0f;

		private int _d4t5timelong = 0;

		private int _d4t5timeunit = 0;

		private float _d4t5feeunit = 0f;

		private float _d4t5feemax = 0f;

		private int _d5t1timelong = 0;

		private int _d5t1timeunit = 0;

		private float _d5t1feeunit = 0f;

		private float _d5t1feemax = 0f;

		private int _d5t2timelong = 0;

		private int _d5t2timeunit = 0;

		private float _d5t2feeunit = 0f;

		private float _d5t2feemax = 0f;

		private int _d5t3timelong = 0;

		private int _d5t3timeunit = 0;

		private float _d5t3feeunit = 0f;

		private float _d5t3feemax = 0f;

		private int _d5t4timelong = 0;

		private int _d5t4timeunit = 0;

		private float _d5t4feeunit = 0f;

		private float _d5t4feemax = 0f;

		private int _d5t5timelong = 0;

		private int _d5t5timeunit = 0;

		private float _d5t5feeunit = 0f;

		private float _d5t5feemax = 0f;

		private int _d6t1timelong = 0;

		private int _d6t1timeunit = 0;

		private float _d6t1feeunit = 0f;

		private float _d6t1feemax = 0f;

		private int _d6t2timelong = 0;

		private int _d6t2timeunit = 0;

		private float _d6t2feeunit = 0f;

		private float _d6t2feemax = 0f;

		private int _d6t3timelong = 0;

		private int _d6t3timeunit = 0;

		private float _d6t3feeunit = 0f;

		private float _d6t3feemax = 0f;

		private int _d6t4timelong = 0;

		private int _d6t4timeunit = 0;

		private float _d6t4feeunit = 0f;

		private float _d6t4feemax = 0f;

		private int _d6t5timelong = 0;

		private int _d6t5timeunit = 0;

		private float _d6t5feeunit = 0f;

		private float _d6t5feemax = 0f;

		private int _d7t1timelong = 0;

		private int _d7t1timeunit = 0;

		private float _d7t1feeunit = 0f;

		private float _d7t1feemax = 0f;

		private int _d7t2timelong = 0;

		private int _d7t2timeunit = 0;

		private float _d7t2feeunit = 0f;

		private float _d7t2feemax = 0f;

		private int _d7t3timelong = 0;

		private int _d7t3timeunit = 0;

		private float _d7t3feeunit = 0f;

		private float _d7t3feemax = 0f;

		private int _d7t4timelong = 0;

		private int _d7t4timeunit = 0;

		private float _d7t4feeunit = 0f;

		private float _d7t4feemax = 0f;

		private int _d7t5timelong = 0;

		private int _d7t5timeunit = 0;

		private float _d7t5feeunit = 0f;

		private float _d7t5feemax = 0f;

		private int _bits_set = 0;

		private int _bits_set2 = 0;

		private DateTime _firstdate = DateTime.Now;

		private DateTime _lastdate = DateTime.Now;

		private int _set_freetime = 0;

		private float _rifeiyongxianzhi = 0f;

		private int _Uxunhuanjifei = 0;

		private float _Lxunhuanjifei = 0f;

		private int _Bxunhuanjifei = 0;

		public string tshuoming { get; set; }

		public string beiyong4 { get; set; }

		public string bSQ24XSXZ { get; set; }

		public string bSQ5ZRXZ { get; set; }

		public string bYSQNJS { get; set; }

		public string Tfangxing { get; set; }

		public int ID_SN
		{
			get
			{
				return _id_sn;
			}
			set
			{
				_id_sn = value;
			}
		}

		public int ID_TYPE
		{
			get
			{
				return _id_type;
			}
			set
			{
				_id_type = value;
			}
		}

		public string NAME
		{
			get
			{
				return _name;
			}
			set
			{
				_name = value;
			}
		}

		public int TIMEDURA1
		{
			get
			{
				return _timedura1;
			}
			set
			{
				_timedura1 = value;
			}
		}

		public int TIMEUNIT1
		{
			get
			{
				return _timeunit1;
			}
			set
			{
				_timeunit1 = value;
			}
		}

		public decimal FEE_UNIT1
		{
			get
			{
				return _fee_unit1;
			}
			set
			{
				_fee_unit1 = value;
			}
		}

		public decimal FEE_MAX_1
		{
			get
			{
				return _fee_max_1;
			}
			set
			{
				_fee_max_1 = value;
			}
		}

		public int TIMEDURA2
		{
			get
			{
				return _timedura2;
			}
			set
			{
				_timedura2 = value;
			}
		}

		public int TIMEUNIT2
		{
			get
			{
				return _timeunit2;
			}
			set
			{
				_timeunit2 = value;
			}
		}

		public decimal FEE_UNIT2
		{
			get
			{
				return _fee_unit2;
			}
			set
			{
				_fee_unit2 = value;
			}
		}

		public decimal FEE_MAX_2
		{
			get
			{
				return _fee_max_2;
			}
			set
			{
				_fee_max_2 = value;
			}
		}

		public int TIMEDURA3
		{
			get
			{
				return _timedura3;
			}
			set
			{
				_timedura3 = value;
			}
		}

		public int TIMEUNIT3
		{
			get
			{
				return _timeunit3;
			}
			set
			{
				_timeunit3 = value;
			}
		}

		public decimal FEE_UNIT3
		{
			get
			{
				return _fee_unit3;
			}
			set
			{
				_fee_unit3 = value;
			}
		}

		public decimal FEE_MAX_3
		{
			get
			{
				return _fee_max_3;
			}
			set
			{
				_fee_max_3 = value;
			}
		}

		public int TIMEDURA4
		{
			get
			{
				return _timedura4;
			}
			set
			{
				_timedura4 = value;
			}
		}

		public int TIMEUNIT4
		{
			get
			{
				return _timeunit4;
			}
			set
			{
				_timeunit4 = value;
			}
		}

		public decimal FEE_UNIT4
		{
			get
			{
				return _fee_unit4;
			}
			set
			{
				_fee_unit4 = value;
			}
		}

		public decimal FEE_MAX_4
		{
			get
			{
				return _fee_max_4;
			}
			set
			{
				_fee_max_4 = value;
			}
		}

		public int TIMEDURA5
		{
			get
			{
				return _timedura5;
			}
			set
			{
				_timedura5 = value;
			}
		}

		public int TIMEUNIT5
		{
			get
			{
				return _timeunit5;
			}
			set
			{
				_timeunit5 = value;
			}
		}

		public decimal FEE_UNIT5
		{
			get
			{
				return _fee_unit5;
			}
			set
			{
				_fee_unit5 = value;
			}
		}

		public decimal FEE_MAX_5
		{
			get
			{
				return _fee_max_5;
			}
			set
			{
				_fee_max_5 = value;
			}
		}

		public int FREEINNTIME
		{
			get
			{
				return _freeinntime;
			}
			set
			{
				_freeinntime = value;
			}
		}

		public int FREEOUTTIME
		{
			get
			{
				return _freeouttime;
			}
			set
			{
				_freeouttime = value;
			}
		}

		public decimal FIXEDINCOME
		{
			get
			{
				return _fixedincome;
			}
			set
			{
				_fixedincome = value;
			}
		}

		public int BEGINHOUR
		{
			get
			{
				return _beginhour;
			}
			set
			{
				_beginhour = value;
			}
		}

		public int BEGINMINU
		{
			get
			{
				return _beginminu;
			}
			set
			{
				_beginminu = value;
			}
		}

		public int D1T1TIMELONG
		{
			get
			{
				return _d1t1timelong;
			}
			set
			{
				_d1t1timelong = value;
			}
		}

		public int D1T1TIMEUNIT
		{
			get
			{
				return _d1t1timeunit;
			}
			set
			{
				_d1t1timeunit = value;
			}
		}

		public float D1T1FEEUNIT
		{
			get
			{
				return _d1t1feeunit;
			}
			set
			{
				_d1t1feeunit = value;
			}
		}

		public float D1T1FEEMAX
		{
			get
			{
				return _d1t1feemax;
			}
			set
			{
				_d1t1feemax = value;
			}
		}

		public int D1T2TIMELONG
		{
			get
			{
				return _d1t2timelong;
			}
			set
			{
				_d1t2timelong = value;
			}
		}

		public int D1T2TIMEUNIT
		{
			get
			{
				return _d1t2timeunit;
			}
			set
			{
				_d1t2timeunit = value;
			}
		}

		public float D1T2FEEUNIT
		{
			get
			{
				return _d1t2feeunit;
			}
			set
			{
				_d1t2feeunit = value;
			}
		}

		public float D1T2FEEMAX
		{
			get
			{
				return _d1t2feemax;
			}
			set
			{
				_d1t2feemax = value;
			}
		}

		public int D1T3TIMELONG
		{
			get
			{
				return _d1t3timelong;
			}
			set
			{
				_d1t3timelong = value;
			}
		}

		public int D1T3TIMEUNIT
		{
			get
			{
				return _d1t3timeunit;
			}
			set
			{
				_d1t3timeunit = value;
			}
		}

		public float D1T3FEEUNIT
		{
			get
			{
				return _d1t3feeunit;
			}
			set
			{
				_d1t3feeunit = value;
			}
		}

		public float D1T3FEEMAX
		{
			get
			{
				return _d1t3feemax;
			}
			set
			{
				_d1t3feemax = value;
			}
		}

		public int D1T4TIMELONG
		{
			get
			{
				return _d1t4timelong;
			}
			set
			{
				_d1t4timelong = value;
			}
		}

		public int D1T4TIMEUNIT
		{
			get
			{
				return _d1t4timeunit;
			}
			set
			{
				_d1t4timeunit = value;
			}
		}

		public float D1T4FEEUNIT
		{
			get
			{
				return _d1t4feeunit;
			}
			set
			{
				_d1t4feeunit = value;
			}
		}

		public float D1T4FEEMAX
		{
			get
			{
				return _d1t4feemax;
			}
			set
			{
				_d1t4feemax = value;
			}
		}

		public int D1T5TIMELONG
		{
			get
			{
				return _d1t5timelong;
			}
			set
			{
				_d1t5timelong = value;
			}
		}

		public int D1T5TIMEUNIT
		{
			get
			{
				return _d1t5timeunit;
			}
			set
			{
				_d1t5timeunit = value;
			}
		}

		public float D1T5FEEUNIT
		{
			get
			{
				return _d1t5feeunit;
			}
			set
			{
				_d1t5feeunit = value;
			}
		}

		public float D1T5FEEMAX
		{
			get
			{
				return _d1t5feemax;
			}
			set
			{
				_d1t5feemax = value;
			}
		}

		public int D2T1TIMELONG
		{
			get
			{
				return _d2t1timelong;
			}
			set
			{
				_d2t1timelong = value;
			}
		}

		public int D2T1TIMEUNIT
		{
			get
			{
				return _d2t1timeunit;
			}
			set
			{
				_d2t1timeunit = value;
			}
		}

		public float D2T1FEEUNIT
		{
			get
			{
				return _d2t1feeunit;
			}
			set
			{
				_d2t1feeunit = value;
			}
		}

		public float D2T1FEEMAX
		{
			get
			{
				return _d2t1feemax;
			}
			set
			{
				_d2t1feemax = value;
			}
		}

		public int D2T2TIMELONG
		{
			get
			{
				return _d2t2timelong;
			}
			set
			{
				_d2t2timelong = value;
			}
		}

		public int D2T2TIMEUNIT
		{
			get
			{
				return _d2t2timeunit;
			}
			set
			{
				_d2t2timeunit = value;
			}
		}

		public float D2T2FEEUNIT
		{
			get
			{
				return _d2t2feeunit;
			}
			set
			{
				_d2t2feeunit = value;
			}
		}

		public float D2T2FEEMAX
		{
			get
			{
				return _d2t2feemax;
			}
			set
			{
				_d2t2feemax = value;
			}
		}

		public int D2T3TIMELONG
		{
			get
			{
				return _d2t3timelong;
			}
			set
			{
				_d2t3timelong = value;
			}
		}

		public int D2T3TIMEUNIT
		{
			get
			{
				return _d2t3timeunit;
			}
			set
			{
				_d2t3timeunit = value;
			}
		}

		public float D2T3FEEUNIT
		{
			get
			{
				return _d2t3feeunit;
			}
			set
			{
				_d2t3feeunit = value;
			}
		}

		public float D2T3FEEMAX
		{
			get
			{
				return _d2t3feemax;
			}
			set
			{
				_d2t3feemax = value;
			}
		}

		public int D2T4TIMELONG
		{
			get
			{
				return _d2t4timelong;
			}
			set
			{
				_d2t4timelong = value;
			}
		}

		public int D2T4TIMEUNIT
		{
			get
			{
				return _d2t4timeunit;
			}
			set
			{
				_d2t4timeunit = value;
			}
		}

		public float D2T4FEEUNIT
		{
			get
			{
				return _d2t4feeunit;
			}
			set
			{
				_d2t4feeunit = value;
			}
		}

		public float D2T4FEEMAX
		{
			get
			{
				return _d2t4feemax;
			}
			set
			{
				_d2t4feemax = value;
			}
		}

		public int D2T5TIMELONG
		{
			get
			{
				return _d2t5timelong;
			}
			set
			{
				_d2t5timelong = value;
			}
		}

		public int D2T5TIMEUNIT
		{
			get
			{
				return _d2t5timeunit;
			}
			set
			{
				_d2t5timeunit = value;
			}
		}

		public float D2T5FEEUNIT
		{
			get
			{
				return _d2t5feeunit;
			}
			set
			{
				_d2t5feeunit = value;
			}
		}

		public float D2T5FEEMAX
		{
			get
			{
				return _d2t5feemax;
			}
			set
			{
				_d2t5feemax = value;
			}
		}

		public int D3T1TIMELONG
		{
			get
			{
				return _d3t1timelong;
			}
			set
			{
				_d3t1timelong = value;
			}
		}

		public int D3T1TIMEUNIT
		{
			get
			{
				return _d3t1timeunit;
			}
			set
			{
				_d3t1timeunit = value;
			}
		}

		public float D3T1FEEUNIT
		{
			get
			{
				return _d3t1feeunit;
			}
			set
			{
				_d3t1feeunit = value;
			}
		}

		public float D3T1FEEMAX
		{
			get
			{
				return _d3t1feemax;
			}
			set
			{
				_d3t1feemax = value;
			}
		}

		public int D3T2TIMELONG
		{
			get
			{
				return _d3t2timelong;
			}
			set
			{
				_d3t2timelong = value;
			}
		}

		public int D3T2TIMEUNIT
		{
			get
			{
				return _d3t2timeunit;
			}
			set
			{
				_d3t2timeunit = value;
			}
		}

		public float D3T2FEEUNIT
		{
			get
			{
				return _d3t2feeunit;
			}
			set
			{
				_d3t2feeunit = value;
			}
		}

		public float D3T2FEEMAX
		{
			get
			{
				return _d3t2feemax;
			}
			set
			{
				_d3t2feemax = value;
			}
		}

		public int D3T3TIMELONG
		{
			get
			{
				return _d3t3timelong;
			}
			set
			{
				_d3t3timelong = value;
			}
		}

		public int D3T3TIMEUNIT
		{
			get
			{
				return _d3t3timeunit;
			}
			set
			{
				_d3t3timeunit = value;
			}
		}

		public float D3T3FEEUNIT
		{
			get
			{
				return _d3t3feeunit;
			}
			set
			{
				_d3t3feeunit = value;
			}
		}

		public float D3T3FEEMAX
		{
			get
			{
				return _d3t3feemax;
			}
			set
			{
				_d3t3feemax = value;
			}
		}

		public int D3T4TIMELONG
		{
			get
			{
				return _d3t4timelong;
			}
			set
			{
				_d3t4timelong = value;
			}
		}

		public int D3T4TIMEUNIT
		{
			get
			{
				return _d3t4timeunit;
			}
			set
			{
				_d3t4timeunit = value;
			}
		}

		public float D3T4FEEUNIT
		{
			get
			{
				return _d3t4feeunit;
			}
			set
			{
				_d3t4feeunit = value;
			}
		}

		public float D3T4FEEMAX
		{
			get
			{
				return _d3t4feemax;
			}
			set
			{
				_d3t4feemax = value;
			}
		}

		public int D3T5TIMELONG
		{
			get
			{
				return _d3t5timelong;
			}
			set
			{
				_d3t5timelong = value;
			}
		}

		public int D3T5TIMEUNIT
		{
			get
			{
				return _d3t5timeunit;
			}
			set
			{
				_d3t5timeunit = value;
			}
		}

		public float D3T5FEEUNIT
		{
			get
			{
				return _d3t5feeunit;
			}
			set
			{
				_d3t5feeunit = value;
			}
		}

		public float D3T5FEEMAX
		{
			get
			{
				return _d3t5feemax;
			}
			set
			{
				_d3t5feemax = value;
			}
		}

		public int D4T1TIMELONG
		{
			get
			{
				return _d4t1timelong;
			}
			set
			{
				_d4t1timelong = value;
			}
		}

		public int D4T1TIMEUNIT
		{
			get
			{
				return _d4t1timeunit;
			}
			set
			{
				_d4t1timeunit = value;
			}
		}

		public float D4T1FEEUNIT
		{
			get
			{
				return _d4t1feeunit;
			}
			set
			{
				_d4t1feeunit = value;
			}
		}

		public float D4T1FEEMAX
		{
			get
			{
				return _d4t1feemax;
			}
			set
			{
				_d4t1feemax = value;
			}
		}

		public int D4T2TIMELONG
		{
			get
			{
				return _d4t2timelong;
			}
			set
			{
				_d4t2timelong = value;
			}
		}

		public int D4T2TIMEUNIT
		{
			get
			{
				return _d4t2timeunit;
			}
			set
			{
				_d4t2timeunit = value;
			}
		}

		public float D4T2FEEUNIT
		{
			get
			{
				return _d4t2feeunit;
			}
			set
			{
				_d4t2feeunit = value;
			}
		}

		public float D4T2FEEMAX
		{
			get
			{
				return _d4t2feemax;
			}
			set
			{
				_d4t2feemax = value;
			}
		}

		public int D4T3TIMELONG
		{
			get
			{
				return _d4t3timelong;
			}
			set
			{
				_d4t3timelong = value;
			}
		}

		public int D4T3TIMEUNIT
		{
			get
			{
				return _d4t3timeunit;
			}
			set
			{
				_d4t3timeunit = value;
			}
		}

		public float D4T3FEEUNIT
		{
			get
			{
				return _d4t3feeunit;
			}
			set
			{
				_d4t3feeunit = value;
			}
		}

		public float D4T3FEEMAX
		{
			get
			{
				return _d4t3feemax;
			}
			set
			{
				_d4t3feemax = value;
			}
		}

		public int D4T4TIMELONG
		{
			get
			{
				return _d4t4timelong;
			}
			set
			{
				_d4t4timelong = value;
			}
		}

		public int D4T4TIMEUNIT
		{
			get
			{
				return _d4t4timeunit;
			}
			set
			{
				_d4t4timeunit = value;
			}
		}

		public float D4T4FEEUNIT
		{
			get
			{
				return _d4t4feeunit;
			}
			set
			{
				_d4t4feeunit = value;
			}
		}

		public float D4T4FEEMAX
		{
			get
			{
				return _d4t4feemax;
			}
			set
			{
				_d4t4feemax = value;
			}
		}

		public int D4T5TIMELONG
		{
			get
			{
				return _d4t5timelong;
			}
			set
			{
				_d4t5timelong = value;
			}
		}

		public int D4T5TIMEUNIT
		{
			get
			{
				return _d4t5timeunit;
			}
			set
			{
				_d4t5timeunit = value;
			}
		}

		public float D4T5FEEUNIT
		{
			get
			{
				return _d4t5feeunit;
			}
			set
			{
				_d4t5feeunit = value;
			}
		}

		public float D4T5FEEMAX
		{
			get
			{
				return _d4t5feemax;
			}
			set
			{
				_d4t5feemax = value;
			}
		}

		public int D5T1TIMELONG
		{
			get
			{
				return _d5t1timelong;
			}
			set
			{
				_d5t1timelong = value;
			}
		}

		public int D5T1TIMEUNIT
		{
			get
			{
				return _d5t1timeunit;
			}
			set
			{
				_d5t1timeunit = value;
			}
		}

		public float D5T1FEEUNIT
		{
			get
			{
				return _d5t1feeunit;
			}
			set
			{
				_d5t1feeunit = value;
			}
		}

		public float D5T1FEEMAX
		{
			get
			{
				return _d5t1feemax;
			}
			set
			{
				_d5t1feemax = value;
			}
		}

		public int D5T2TIMELONG
		{
			get
			{
				return _d5t2timelong;
			}
			set
			{
				_d5t2timelong = value;
			}
		}

		public int D5T2TIMEUNIT
		{
			get
			{
				return _d5t2timeunit;
			}
			set
			{
				_d5t2timeunit = value;
			}
		}

		public float D5T2FEEUNIT
		{
			get
			{
				return _d5t2feeunit;
			}
			set
			{
				_d5t2feeunit = value;
			}
		}

		public float D5T2FEEMAX
		{
			get
			{
				return _d5t2feemax;
			}
			set
			{
				_d5t2feemax = value;
			}
		}

		public int D5T3TIMELONG
		{
			get
			{
				return _d5t3timelong;
			}
			set
			{
				_d5t3timelong = value;
			}
		}

		public int D5T3TIMEUNIT
		{
			get
			{
				return _d5t3timeunit;
			}
			set
			{
				_d5t3timeunit = value;
			}
		}

		public float D5T3FEEUNIT
		{
			get
			{
				return _d5t3feeunit;
			}
			set
			{
				_d5t3feeunit = value;
			}
		}

		public float D5T3FEEMAX
		{
			get
			{
				return _d5t3feemax;
			}
			set
			{
				_d5t3feemax = value;
			}
		}

		public int D5T4TIMELONG
		{
			get
			{
				return _d5t4timelong;
			}
			set
			{
				_d5t4timelong = value;
			}
		}

		public int D5T4TIMEUNIT
		{
			get
			{
				return _d5t4timeunit;
			}
			set
			{
				_d5t4timeunit = value;
			}
		}

		public float D5T4FEEUNIT
		{
			get
			{
				return _d5t4feeunit;
			}
			set
			{
				_d5t4feeunit = value;
			}
		}

		public float D5T4FEEMAX
		{
			get
			{
				return _d5t4feemax;
			}
			set
			{
				_d5t4feemax = value;
			}
		}

		public int D5T5TIMELONG
		{
			get
			{
				return _d5t5timelong;
			}
			set
			{
				_d5t5timelong = value;
			}
		}

		public int D5T5TIMEUNIT
		{
			get
			{
				return _d5t5timeunit;
			}
			set
			{
				_d5t5timeunit = value;
			}
		}

		public float D5T5FEEUNIT
		{
			get
			{
				return _d5t5feeunit;
			}
			set
			{
				_d5t5feeunit = value;
			}
		}

		public float D5T5FEEMAX
		{
			get
			{
				return _d5t5feemax;
			}
			set
			{
				_d5t5feemax = value;
			}
		}

		public int D6T1TIMELONG
		{
			get
			{
				return _d6t1timelong;
			}
			set
			{
				_d6t1timelong = value;
			}
		}

		public int D6T1TIMEUNIT
		{
			get
			{
				return _d6t1timeunit;
			}
			set
			{
				_d6t1timeunit = value;
			}
		}

		public float D6T1FEEUNIT
		{
			get
			{
				return _d6t1feeunit;
			}
			set
			{
				_d6t1feeunit = value;
			}
		}

		public float D6T1FEEMAX
		{
			get
			{
				return _d6t1feemax;
			}
			set
			{
				_d6t1feemax = value;
			}
		}

		public int D6T2TIMELONG
		{
			get
			{
				return _d6t2timelong;
			}
			set
			{
				_d6t2timelong = value;
			}
		}

		public int D6T2TIMEUNIT
		{
			get
			{
				return _d6t2timeunit;
			}
			set
			{
				_d6t2timeunit = value;
			}
		}

		public float D6T2FEEUNIT
		{
			get
			{
				return _d6t2feeunit;
			}
			set
			{
				_d6t2feeunit = value;
			}
		}

		public float D6T2FEEMAX
		{
			get
			{
				return _d6t2feemax;
			}
			set
			{
				_d6t2feemax = value;
			}
		}

		public int D6T3TIMELONG
		{
			get
			{
				return _d6t3timelong;
			}
			set
			{
				_d6t3timelong = value;
			}
		}

		public int D6T3TIMEUNIT
		{
			get
			{
				return _d6t3timeunit;
			}
			set
			{
				_d6t3timeunit = value;
			}
		}

		public float D6T3FEEUNIT
		{
			get
			{
				return _d6t3feeunit;
			}
			set
			{
				_d6t3feeunit = value;
			}
		}

		public float D6T3FEEMAX
		{
			get
			{
				return _d6t3feemax;
			}
			set
			{
				_d6t3feemax = value;
			}
		}

		public int D6T4TIMELONG
		{
			get
			{
				return _d6t4timelong;
			}
			set
			{
				_d6t4timelong = value;
			}
		}

		public int D6T4TIMEUNIT
		{
			get
			{
				return _d6t4timeunit;
			}
			set
			{
				_d6t4timeunit = value;
			}
		}

		public float D6T4FEEUNIT
		{
			get
			{
				return _d6t4feeunit;
			}
			set
			{
				_d6t4feeunit = value;
			}
		}

		public float D6T4FEEMAX
		{
			get
			{
				return _d6t4feemax;
			}
			set
			{
				_d6t4feemax = value;
			}
		}

		public int D6T5TIMELONG
		{
			get
			{
				return _d6t5timelong;
			}
			set
			{
				_d6t5timelong = value;
			}
		}

		public int D6T5TIMEUNIT
		{
			get
			{
				return _d6t5timeunit;
			}
			set
			{
				_d6t5timeunit = value;
			}
		}

		public float D6T5FEEUNIT
		{
			get
			{
				return _d6t5feeunit;
			}
			set
			{
				_d6t5feeunit = value;
			}
		}

		public float D6T5FEEMAX
		{
			get
			{
				return _d6t5feemax;
			}
			set
			{
				_d6t5feemax = value;
			}
		}

		public int D7T1TIMELONG
		{
			get
			{
				return _d7t1timelong;
			}
			set
			{
				_d7t1timelong = value;
			}
		}

		public int D7T1TIMEUNIT
		{
			get
			{
				return _d7t1timeunit;
			}
			set
			{
				_d7t1timeunit = value;
			}
		}

		public float D7T1FEEUNIT
		{
			get
			{
				return _d7t1feeunit;
			}
			set
			{
				_d7t1feeunit = value;
			}
		}

		public float D7T1FEEMAX
		{
			get
			{
				return _d7t1feemax;
			}
			set
			{
				_d7t1feemax = value;
			}
		}

		public int D7T2TIMELONG
		{
			get
			{
				return _d7t2timelong;
			}
			set
			{
				_d7t2timelong = value;
			}
		}

		public int D7T2TIMEUNIT
		{
			get
			{
				return _d7t2timeunit;
			}
			set
			{
				_d7t2timeunit = value;
			}
		}

		public float D7T2FEEUNIT
		{
			get
			{
				return _d7t2feeunit;
			}
			set
			{
				_d7t2feeunit = value;
			}
		}

		public float D7T2FEEMAX
		{
			get
			{
				return _d7t2feemax;
			}
			set
			{
				_d7t2feemax = value;
			}
		}

		public int D7T3TIMELONG
		{
			get
			{
				return _d7t3timelong;
			}
			set
			{
				_d7t3timelong = value;
			}
		}

		public int D7T3TIMEUNIT
		{
			get
			{
				return _d7t3timeunit;
			}
			set
			{
				_d7t3timeunit = value;
			}
		}

		public float D7T3FEEUNIT
		{
			get
			{
				return _d7t3feeunit;
			}
			set
			{
				_d7t3feeunit = value;
			}
		}

		public float D7T3FEEMAX
		{
			get
			{
				return _d7t3feemax;
			}
			set
			{
				_d7t3feemax = value;
			}
		}

		public int D7T4TIMELONG
		{
			get
			{
				return _d7t4timelong;
			}
			set
			{
				_d7t4timelong = value;
			}
		}

		public int D7T4TIMEUNIT
		{
			get
			{
				return _d7t4timeunit;
			}
			set
			{
				_d7t4timeunit = value;
			}
		}

		public float D7T4FEEUNIT
		{
			get
			{
				return _d7t4feeunit;
			}
			set
			{
				_d7t4feeunit = value;
			}
		}

		public float D7T4FEEMAX
		{
			get
			{
				return _d7t4feemax;
			}
			set
			{
				_d7t4feemax = value;
			}
		}

		public int D7T5TIMELONG
		{
			get
			{
				return _d7t5timelong;
			}
			set
			{
				_d7t5timelong = value;
			}
		}

		public int D7T5TIMEUNIT
		{
			get
			{
				return _d7t5timeunit;
			}
			set
			{
				_d7t5timeunit = value;
			}
		}

		public float D7T5FEEUNIT
		{
			get
			{
				return _d7t5feeunit;
			}
			set
			{
				_d7t5feeunit = value;
			}
		}

		public float D7T5FEEMAX
		{
			get
			{
				return _d7t5feemax;
			}
			set
			{
				_d7t5feemax = value;
			}
		}

		public int BITS_SET
		{
			get
			{
				return _bits_set;
			}
			set
			{
				_bits_set = value;
			}
		}

		public int BITS_SET2
		{
			get
			{
				return _bits_set2;
			}
			set
			{
				_bits_set2 = value;
			}
		}

		public DateTime FIRSTDATE
		{
			get
			{
				return _firstdate;
			}
			set
			{
				_firstdate = value;
			}
		}

		public DateTime LASTDATE
		{
			get
			{
				return _lastdate;
			}
			set
			{
				_lastdate = value;
			}
		}

		public int SET_FREETIME
		{
			get
			{
				return _set_freetime;
			}
			set
			{
				_set_freetime = value;
			}
		}

		public float rifeiyongxianzhi
		{
			get
			{
				return _rifeiyongxianzhi;
			}
			set
			{
				_rifeiyongxianzhi = value;
			}
		}

		public int Uxunhuanjifei
		{
			get
			{
				return _Uxunhuanjifei;
			}
			set
			{
				_Uxunhuanjifei = value;
			}
		}

		public float Lxunhuanjifei
		{
			get
			{
				return _Lxunhuanjifei;
			}
			set
			{
				_Lxunhuanjifei = value;
			}
		}

		public int Bxunhuanjifei
		{
			get
			{
				return _Bxunhuanjifei;
			}
			set
			{
				_Bxunhuanjifei = value;
			}
		}
	}public class Fees {
public static decimal getFeeshiduan(M_Card mycard, M_FEE myfee, DateTime dt)
		{
			decimal num = default(decimal);
			decimal num2 = default(decimal);
			int num3 = myfee.TIMEDURA1 + myfee.TIMEDURA2 + myfee.TIMEDURA3 + myfee.TIMEDURA4 + myfee.TIMEDURA5;
			if (num3 <= 0)
			{
				return 0m;
			}
			int num4 = myfee.TIMEDURA1 * 60;
			int num5 = myfee.TIMEDURA2 * 60;
			int num6 = myfee.TIMEDURA3 * 60;
			int num7 = myfee.TIMEDURA4 * 60;
			int num8 = myfee.TIMEDURA5 * 60;
			DateTime dateTime = Convert.ToDateTime(mycard.INNTIME);
			int num9 = Convert.ToInt32((dt - dateTime).TotalMinutes);
			try
			{
				if (num9 <= 0)
				{
					return 0m;
				}
				int num10 = 0;
				if (num9 < num4)
				{
					num3 = num9 / myfee.TIMEUNIT1;
					num10 = num9 % myfee.TIMEUNIT1;
					if (num10 > myfee.FREEOUTTIME)
					{
						num3++;
					}
					num2 = myfee.FEE_UNIT1 * (decimal)num3;
					if (0m < myfee.FEE_MAX_1 && myfee.FEE_MAX_1 < num2)
					{
						num2 = myfee.FEE_MAX_1;
					}
					num9 = 0;
					num = num2;
					if (num < 0m)
					{
						num = default(decimal);
					}
					return num;
				}
				num3 = num4 / myfee.TIMEUNIT1;
				num10 = num4 % myfee.TIMEUNIT1;
				if (num10 > myfee.FREEOUTTIME)
				{
					num3++;
				}
				num2 = myfee.FEE_UNIT1 * (decimal)num3;
				if (0m < myfee.FEE_MAX_1 && myfee.FEE_MAX_1 < num2)
				{
					num2 = myfee.FEE_MAX_1;
				}
				num9 -= num4;
				num = num2;
				if (num9 < num5)
				{
					num3 = num9 / myfee.TIMEUNIT2;
					num10 = num9 % myfee.TIMEUNIT2;
					if (num10 > myfee.FREEOUTTIME)
					{
						num3++;
					}
					num2 = myfee.FEE_UNIT2 * (decimal)num3;
					if (0m < myfee.FEE_MAX_2 && myfee.FEE_MAX_2 < num2)
					{
						num2 = myfee.FEE_MAX_2;
					}
					num9 = 0;
					num += num2;
					if (num < 0m)
					{
						num = default(decimal);
					}
					return num;
				}
				num3 = num5 / myfee.TIMEUNIT2;
				num10 = num5 % myfee.TIMEUNIT2;
				if (num10 > myfee.FREEOUTTIME)
				{
					num3++;
				}
				num2 = myfee.FEE_UNIT2 * (decimal)num3;
				if (0m < myfee.FEE_MAX_2 && myfee.FEE_MAX_2 < num2)
				{
					num2 = myfee.FEE_MAX_2;
				}
				num9 -= num5;
				num += num2;
				if (num9 < num6)
				{
					num3 = num9 / myfee.TIMEUNIT3;
					num10 = num9 % myfee.TIMEUNIT3;
					if (num10 > myfee.FREEOUTTIME)
					{
						num3++;
					}
					num2 = myfee.FEE_UNIT3 * (decimal)num3;
					if (0m < myfee.FEE_MAX_3 && myfee.FEE_MAX_3 < num2)
					{
						num2 = myfee.FEE_MAX_3;
					}
					num9 = 0;
					num += num2;
					if (num < 0m)
					{
						num = default(decimal);
					}
					return num;
				}
				num3 = num6 / myfee.TIMEUNIT3;
				num10 = num6 % myfee.TIMEUNIT3;
				if (num10 > myfee.FREEOUTTIME)
				{
					num3++;
				}
				num2 = myfee.FEE_UNIT3 * (decimal)num3;
				if (0m < myfee.FEE_MAX_3 && myfee.FEE_MAX_3 < num2)
				{
					num2 = myfee.FEE_MAX_3;
				}
				num9 -= num6;
				num += num2;
				if (num9 == 0)
				{
					if (num < 0m)
					{
						num = default(decimal);
					}
					return num;
				}
				while (num9 > 0)
				{
					if (num9 < num7)
					{
						num3 = num9 / myfee.TIMEUNIT4;
						num10 = num9 % myfee.TIMEUNIT4;
						if (num10 > myfee.FREEOUTTIME)
						{
							num3++;
						}
						num2 = myfee.FEE_UNIT4 * (decimal)num3;
						if (0m < myfee.FEE_MAX_4 && myfee.FEE_MAX_4 < num2)
						{
							num2 = myfee.FEE_MAX_4;
						}
						num9 = 0;
						num += num2;
						if (num < 0m)
						{
							num = default(decimal);
						}
						return num;
					}
					num3 = num7 / myfee.TIMEUNIT4;
					num10 = num7 % myfee.TIMEUNIT4;
					if (num10 > myfee.FREEOUTTIME)
					{
						num3++;
					}
					num2 = myfee.FEE_UNIT4 * (decimal)num3;
					if (0m < myfee.FEE_MAX_4 && myfee.FEE_MAX_4 < num2)
					{
						num2 = myfee.FEE_MAX_4;
					}
					num9 -= num7;
					num += num2;
					if (num9 < num8)
					{
						num3 = num9 / myfee.TIMEUNIT5;
						num10 = num9 % myfee.TIMEUNIT5;
						if (num10 > myfee.FREEOUTTIME)
						{
							num3++;
						}
						num2 = myfee.FEE_UNIT5 * (decimal)num3;
						if (0m < myfee.FEE_MAX_5 && myfee.FEE_MAX_5 < num2)
						{
							num2 = myfee.FEE_MAX_5;
						}
						num9 = 0;
						num += num2;
						if (num < 0m)
						{
							num = default(decimal);
						}
						return num;
					}
					num3 = num8 / myfee.TIMEUNIT5;
					num10 = num8 % myfee.TIMEUNIT5;
					if (num10 > myfee.FREEOUTTIME)
					{
						num3++;
					}
					num2 = myfee.FEE_UNIT5 * (decimal)num3;
					if (0m < myfee.FEE_MAX_5 && myfee.FEE_MAX_5 < num2)
					{
						num2 = myfee.FEE_MAX_5;
					}
					num9 -= num8;
					num += num2;
				}
			}
			finally
			{
			}
			if (num < 0m)
			{
				num = default(decimal);
			}
			return num;
		}
public static decimal getFeeshiqu(M_Card myc, M_FEE myf, DateTime dt)
		{
			int[,] array = new int[7, 5]
			{
				{ myf.D1T1TIMELONG, myf.D1T2TIMELONG, myf.D1T3TIMELONG, myf.D1T4TIMELONG, myf.D1T5TIMELONG },
				{ myf.D2T1TIMELONG, myf.D2T2TIMELONG, myf.D2T3TIMELONG, myf.D2T4TIMELONG, myf.D2T5TIMELONG },
				{ myf.D3T1TIMELONG, myf.D3T2TIMELONG, myf.D3T3TIMELONG, myf.D3T4TIMELONG, myf.D3T5TIMELONG },
				{ myf.D4T1TIMELONG, myf.D4T2TIMELONG, myf.D4T3TIMELONG, myf.D4T4TIMELONG, myf.D4T5TIMELONG },
				{ myf.D5T1TIMELONG, myf.D5T2TIMELONG, myf.D5T3TIMELONG, myf.D5T4TIMELONG, myf.D5T5TIMELONG },
				{ myf.D6T1TIMELONG, myf.D6T2TIMELONG, myf.D6T3TIMELONG, myf.D6T4TIMELONG, myf.D6T5TIMELONG },
				{ myf.D7T1TIMELONG, myf.D7T2TIMELONG, myf.D7T3TIMELONG, myf.D7T4TIMELONG, myf.D7T5TIMELONG }
			};
			int[,] array2 = new int[7, 5]
			{
				{ myf.D1T1TIMEUNIT, myf.D1T2TIMEUNIT, myf.D1T3TIMEUNIT, myf.D1T4TIMEUNIT, myf.D1T5TIMEUNIT },
				{ myf.D2T1TIMEUNIT, myf.D2T2TIMEUNIT, myf.D2T3TIMEUNIT, myf.D2T4TIMEUNIT, myf.D1T5TIMEUNIT },
				{ myf.D3T1TIMEUNIT, myf.D3T2TIMEUNIT, myf.D3T3TIMEUNIT, myf.D3T4TIMEUNIT, myf.D3T5TIMEUNIT },
				{ myf.D4T1TIMEUNIT, myf.D4T2TIMEUNIT, myf.D4T3TIMEUNIT, myf.D4T4TIMEUNIT, myf.D4T5TIMEUNIT },
				{ myf.D5T1TIMEUNIT, myf.D5T2TIMEUNIT, myf.D5T3TIMEUNIT, myf.D5T4TIMEUNIT, myf.D5T5TIMEUNIT },
				{ myf.D6T1TIMEUNIT, myf.D6T2TIMEUNIT, myf.D6T3TIMEUNIT, myf.D6T4TIMEUNIT, myf.D6T5TIMEUNIT },
				{ myf.D7T1TIMEUNIT, myf.D7T2TIMEUNIT, myf.D7T3TIMEUNIT, myf.D7T4TIMEUNIT, myf.D7T5TIMEUNIT }
			};
			float[,] array3 = new float[7, 5]
			{
				{ myf.D1T1FEEUNIT, myf.D1T2FEEUNIT, myf.D1T3FEEUNIT, myf.D1T4FEEUNIT, myf.D1T5FEEUNIT },
				{ myf.D2T1FEEUNIT, myf.D2T2FEEUNIT, myf.D2T3FEEUNIT, myf.D2T4FEEUNIT, myf.D2T5FEEUNIT },
				{ myf.D3T1FEEUNIT, myf.D3T2FEEUNIT, myf.D3T3FEEUNIT, myf.D3T4FEEUNIT, myf.D3T5FEEUNIT },
				{ myf.D4T1FEEUNIT, myf.D4T2FEEUNIT, myf.D4T3FEEUNIT, myf.D4T4FEEUNIT, myf.D4T5FEEUNIT },
				{ myf.D5T1FEEUNIT, myf.D5T2FEEUNIT, myf.D5T3FEEUNIT, myf.D5T4FEEUNIT, myf.D5T5FEEUNIT },
				{ myf.D6T1FEEUNIT, myf.D6T2FEEUNIT, myf.D6T3FEEUNIT, myf.D6T4FEEUNIT, myf.D6T5FEEUNIT },
				{ myf.D7T1FEEUNIT, myf.D7T2FEEUNIT, myf.D7T3FEEUNIT, myf.D7T4FEEUNIT, myf.D7T5FEEUNIT }
			};
			float[,] array4 = new float[7, 5]
			{
				{ myf.D1T1FEEMAX, myf.D1T2FEEMAX, myf.D1T3FEEMAX, myf.D1T4FEEMAX, myf.D1T5FEEMAX },
				{ myf.D2T1FEEMAX, myf.D2T2FEEMAX, myf.D2T3FEEMAX, myf.D2T4FEEMAX, myf.D2T5FEEMAX },
				{ myf.D3T1FEEMAX, myf.D3T2FEEMAX, myf.D3T3FEEMAX, myf.D3T4FEEMAX, myf.D3T5FEEMAX },
				{ myf.D4T1FEEMAX, myf.D4T2FEEMAX, myf.D4T3FEEMAX, myf.D4T4FEEMAX, myf.D4T5FEEMAX },
				{ myf.D5T1FEEMAX, myf.D5T2FEEMAX, myf.D5T3FEEMAX, myf.D5T4FEEMAX, myf.D5T5FEEMAX },
				{ myf.D6T1FEEMAX, myf.D6T2FEEMAX, myf.D6T3FEEMAX, myf.D6T4FEEMAX, myf.D6T5FEEMAX },
				{ myf.D7T1FEEMAX, myf.D7T2FEEMAX, myf.D7T3FEEMAX, myf.D7T4FEEMAX, myf.D7T5FEEMAX }
			};
			DateTime dateTime = Convert.ToDateTime(myc.INNTIME);
			float num = 0f;
			int num2 = 0;
			int num3 = Convert.ToInt32((dt - dateTime).TotalMinutes);
			if (num3 <= 0)
			{
				return 0m;
			}
			if (myf.Bxunhuanjifei == 1)
			{
				num2 = (dt - dateTime).Days;
				dateTime = dateTime.AddDays(num2);
			}
			int num4 = Convert.ToChar(dateTime.DayOfWeek);
			float num5 = 0f;
			while (dateTime.AddDays(1.0) < dt && myf.bSQ24XSXZ == "1" && myc.ID_TYPE != 7)
			{
				dateTime = dateTime.AddDays(1.0);
				num4 = Convert.ToChar(dateTime.DayOfWeek);
				num5 += array4[num4, 4];
			}
			num3 = Convert.ToInt32((dt - dateTime).TotalMinutes);
			double totalDays = (Convert.ToDateTime(string.Format("{0}-{1}-{2}", dt.Year, dt.Month, dt.Day)) - dateTime).TotalDays;
			totalDays = Math.Ceiling(totalDays);
			int num6 = Convert.ToInt32(totalDays);
			num4 = Convert.ToChar(dateTime.DayOfWeek);
			int num7 = myf.BEGINHOUR * 60 + myf.BEGINMINU;
			int num8 = dateTime.Hour * 60 + dateTime.Minute;
			if (num8 < num7)
			{
				num4--;
				if (num4 < 0)
				{
					num4 = 6;
				}
				num8 += 1440;
				num6++;
			}
			int num9 = 0;
			int num10 = 0;
			int num11 = 0;
			int num12 = 0;
			float num13 = 0f;
			float num14 = 0f;
			int num15 = 0;
			bool flag = true;
			bool flag2 = false;
			for (int i = 0; i <= num6; i++)
			{
				num7 = myf.BEGINHOUR * 60 + myf.BEGINMINU;
				for (int j = 0; j < 5; j++)
				{
					num15 = num7 + array[num4, j];
					if (array[num4, j] == 0)
					{
						continue;
					}
					if (flag && num8 >= num15)
					{
						num7 += array[num4, j];
						continue;
					}
					if (flag)
					{
						num12 = num15 - num8;
						flag = false;
					}
					else
					{
						num12 = array[num4, j] + num11;
					}
					if (num12 + num10 > num3)
					{
						num12 = num3 - num10;
						flag2 = true;
					}
					num10 += num12;
					if (array2[num4, j] <= 0)
					{
						return 0m;
					}
					num9 = num12 / array2[num4, j];
					num11 = num12 % array2[num4, j];
					if (flag2)
					{
						if (num11 > 0 && num11 > myf.FREEOUTTIME)
						{
							num9++;
						}
					}
					else if (num11 > 0 && myf.bYSQNJS == "1")
					{
						num9++;
						num11 = 0;
					}
					num13 = array3[num4, j] * (float)num9;
					if (array4[num4, j] > 0f && num13 > array4[num4, j])
					{
						num13 = array4[num4, j];
						num10 += num11;
						num11 = 0;
					}
					num14 += num13;
					num8 = num7;
					num7 += array[num4, j];
					if (flag2)
					{
						break;
					}
				}
				if (!(myf.bSQ5ZRXZ == "1") && (!(myf.bSQ24XSXZ == "1") || myc.ID_TYPE == 7) && myf.rifeiyongxianzhi > 0f && myf.rifeiyongxianzhi < num14)
				{
					num14 = myf.rifeiyongxianzhi;
				}
				if (myf.bSQ5ZRXZ == "1" && array4[num4, 4] > 0f && num14 > array4[num4, 4])
				{
					num14 = array4[num4, 4];
				}
				num += num14;
				num14 = 0f;
				if (myf.bSQ24XSXZ == "1" && myc.ID_TYPE != 7 && array4[num4, 4] > 0f && num > array4[num4, 4])
				{
					num = array4[num4, 4];
				}
				if (flag2)
				{
					break;
				}
				num4++;
				if (num4 > 6)
				{
					num4 = 0;
				}
			}
			if (myf.bSQ24XSXZ == "1" && myc.ID_TYPE != 7)
			{
				num += num5;
			}
			if (myf.Bxunhuanjifei == 1)
			{
				if (myf.Lxunhuanjifei < num)
				{
					num = myf.Lxunhuanjifei;
				}
				num += myf.Lxunhuanjifei * (float)num2;
			}
			if (num < 0f)
			{
				num = 0f;
			}
			return Convert.ToDecimal(num);
		}
public static decimal getFeequduan(M_Card myc, M_FEE myf, DateTime dt)
		{
			int[,] array = new int[7, 5]
			{
				{ myf.D1T1TIMELONG, myf.D1T2TIMELONG, myf.D1T3TIMELONG, myf.D1T4TIMELONG, myf.D1T5TIMELONG },
				{ myf.D2T1TIMELONG, myf.D2T2TIMELONG, myf.D2T3TIMELONG, myf.D2T4TIMELONG, myf.D2T5TIMELONG },
				{ myf.D3T1TIMELONG, myf.D3T2TIMELONG, myf.D3T3TIMELONG, myf.D3T4TIMELONG, myf.D3T5TIMELONG },
				{ myf.D4T1TIMELONG, myf.D4T2TIMELONG, myf.D4T3TIMELONG, myf.D4T4TIMELONG, myf.D4T5TIMELONG },
				{ myf.D5T1TIMELONG, myf.D5T2TIMELONG, myf.D5T3TIMELONG, myf.D5T4TIMELONG, myf.D5T5TIMELONG },
				{ myf.D6T1TIMELONG, myf.D6T2TIMELONG, myf.D6T3TIMELONG, myf.D6T4TIMELONG, myf.D6T5TIMELONG },
				{ myf.D7T1TIMELONG, myf.D7T2TIMELONG, myf.D7T3TIMELONG, myf.D7T4TIMELONG, myf.D7T5TIMELONG }
			};
			int[,] array2 = new int[7, 5]
			{
				{ myf.D1T1TIMEUNIT, myf.D1T2TIMEUNIT, myf.D1T3TIMEUNIT, myf.D1T4TIMEUNIT, myf.D1T5TIMEUNIT },
				{ myf.D2T1TIMEUNIT, myf.D2T2TIMEUNIT, myf.D2T3TIMEUNIT, myf.D2T4TIMEUNIT, myf.D1T5TIMEUNIT },
				{ myf.D3T1TIMEUNIT, myf.D3T2TIMEUNIT, myf.D3T3TIMEUNIT, myf.D3T4TIMEUNIT, myf.D3T5TIMEUNIT },
				{ myf.D4T1TIMEUNIT, myf.D4T2TIMEUNIT, myf.D4T3TIMEUNIT, myf.D4T4TIMEUNIT, myf.D4T5TIMEUNIT },
				{ myf.D5T1TIMEUNIT, myf.D5T2TIMEUNIT, myf.D5T3TIMEUNIT, myf.D5T4TIMEUNIT, myf.D5T5TIMEUNIT },
				{ myf.D6T1TIMEUNIT, myf.D6T2TIMEUNIT, myf.D6T3TIMEUNIT, myf.D6T4TIMEUNIT, myf.D6T5TIMEUNIT },
				{ myf.D7T1TIMEUNIT, myf.D7T2TIMEUNIT, myf.D7T3TIMEUNIT, myf.D7T4TIMEUNIT, myf.D7T5TIMEUNIT }
			};
			float[,] array3 = new float[7, 5]
			{
				{ myf.D1T1FEEUNIT, myf.D1T2FEEUNIT, myf.D1T3FEEUNIT, myf.D1T4FEEUNIT, myf.D1T5FEEUNIT },
				{ myf.D2T1FEEUNIT, myf.D2T2FEEUNIT, myf.D2T3FEEUNIT, myf.D2T4FEEUNIT, myf.D2T5FEEUNIT },
				{ myf.D3T1FEEUNIT, myf.D3T2FEEUNIT, myf.D3T3FEEUNIT, myf.D3T4FEEUNIT, myf.D3T5FEEUNIT },
				{ myf.D4T1FEEUNIT, myf.D4T2FEEUNIT, myf.D4T3FEEUNIT, myf.D4T4FEEUNIT, myf.D4T5FEEUNIT },
				{ myf.D5T1FEEUNIT, myf.D5T2FEEUNIT, myf.D5T3FEEUNIT, myf.D5T4FEEUNIT, myf.D5T5FEEUNIT },
				{ myf.D6T1FEEUNIT, myf.D6T2FEEUNIT, myf.D6T3FEEUNIT, myf.D6T4FEEUNIT, myf.D6T5FEEUNIT },
				{ myf.D7T1FEEUNIT, myf.D7T2FEEUNIT, myf.D7T3FEEUNIT, myf.D7T4FEEUNIT, myf.D7T5FEEUNIT }
			};
			float[,] array4 = new float[7, 5]
			{
				{ myf.D1T1FEEMAX, myf.D1T2FEEMAX, myf.D1T3FEEMAX, myf.D1T4FEEMAX, myf.D1T5FEEMAX },
				{ myf.D2T1FEEMAX, myf.D2T2FEEMAX, myf.D2T3FEEMAX, myf.D2T4FEEMAX, myf.D2T5FEEMAX },
				{ myf.D3T1FEEMAX, myf.D3T2FEEMAX, myf.D3T3FEEMAX, myf.D3T4FEEMAX, myf.D3T5FEEMAX },
				{ myf.D4T1FEEMAX, myf.D4T2FEEMAX, myf.D4T3FEEMAX, myf.D4T4FEEMAX, myf.D4T5FEEMAX },
				{ myf.D5T1FEEMAX, myf.D5T2FEEMAX, myf.D5T3FEEMAX, myf.D5T4FEEMAX, myf.D5T5FEEMAX },
				{ myf.D6T1FEEMAX, myf.D6T2FEEMAX, myf.D6T3FEEMAX, myf.D6T4FEEMAX, myf.D6T5FEEMAX },
				{ myf.D7T1FEEMAX, myf.D7T2FEEMAX, myf.D7T3FEEMAX, myf.D7T4FEEMAX, myf.D7T5FEEMAX }
			};
			DateTime dateTime = Convert.ToDateTime(myc.INNTIME);
			float num = 0f;
			int num2 = 0;
			int num3 = Convert.ToInt32((dt - dateTime).TotalMinutes);
			if (num3 <= 0)
			{
				return 0m;
			}
			if (myf.Bxunhuanjifei == 1)
			{
				num2 = (dt - dateTime).Days;
				dateTime = dateTime.AddDays(num2);
			}
			int num4 = Convert.ToChar(dateTime.DayOfWeek);
			float num5 = 0f;
			while (dateTime.AddDays(1.0) < dt && myf.bSQ24XSXZ == "1" && myc.ID_TYPE != 7)
			{
				dateTime = dateTime.AddDays(1.0);
				num4 = Convert.ToChar(dateTime.DayOfWeek);
				num5 += array4[num4, 4];
			}
			num3 = Convert.ToInt32((dt - dateTime).TotalMinutes);
			double totalDays = (Convert.ToDateTime(string.Format("{0}-{1}-{2}", dt.Year, dt.Month, dt.Day)) - dateTime).TotalDays;
			totalDays = Math.Ceiling(totalDays);
			int num6 = Convert.ToInt32(totalDays);
			num4 = Convert.ToChar(dateTime.DayOfWeek);
			int num7 = myf.BEGINHOUR * 60 + myf.BEGINMINU;
			int num8 = dateTime.Hour * 60 + dateTime.Minute;
			if (num8 < num7)
			{
				num4--;
				if (num4 < 0)
				{
					num4 = 6;
				}
				num8 += 1440;
				num6++;
			}
			int num9 = 0;
			int num10 = 0;
			int num11 = 0;
			int num12 = 0;
			float num13 = 0f;
			float num14 = 0f;
			int num15 = 0;
			bool flag = true;
			bool flag2 = false;
			for (int i = 0; i <= num6; i++)
			{
				num7 = myf.BEGINHOUR * 60 + myf.BEGINMINU;
				for (int j = 0; j < 3; j++)
				{
					if (j == 1)
					{
						continue;
					}
					num15 = num7 + array[num4, j];
					if (array[num4, j] == 0)
					{
						continue;
					}
					if (flag && num8 >= num15)
					{
						num7 += array[num4, j];
						continue;
					}
					if (flag)
					{
						num12 = num15 - num8;
						flag = false;
					}
					else
					{
						num12 = array[num4, j] + num11;
					}
					if (num12 + num10 > num3)
					{
						num12 = num3 - num10;
						num12 += num11;
						flag2 = true;
					}
					num10 += num12;
					if (array2[num4, j] <= 0)
					{
						return 0m;
					}
					if (num12 < array[num4, j + 1])
					{
						num9 = num12 % array2[num4, j];
						if (flag2 && num9 <= myf.FREEOUTTIME)
						{
							num9 = 0;
						}
						if (num9 > 0 && (myf.bYSQNJS == "1" || flag2))
						{
							num9 = num12 / array2[num4, j] + 1;
							num11 = 0;
						}
						else
						{
							num11 = num9;
							num9 = num12 / array2[num4, j];
						}
						num13 = array3[num4, j] * (float)num9;
					}
					else
					{
						num9 = array[num4, j + 1] % array2[num4, j];
						if (flag2 && num9 <= myf.FREEOUTTIME)
						{
							num9 = 0;
						}
						if (num9 > 0 && (myf.bYSQNJS == "1" || flag2))
						{
							num9 = array[num4, j + 1] / array2[num4, j] + 1;
							num11 = 0;
						}
						else
						{
							num11 = num9;
							num9 = array[num4, j + 1] / array2[num4, j];
						}
						num13 = array3[num4, j] * (float)num9;
						num12 = num12 - array[num4, j + 1] + num11;
						num9 = num12 % array2[num4, j + 1];
						if (flag2 && num9 <= myf.FREEOUTTIME)
						{
							num9 = 0;
						}
						if (num9 > 0 && (myf.bYSQNJS == "1" || flag2))
						{
							num9 = num12 / array2[num4, j] + 1;
							num11 = 0;
						}
						else
						{
							num11 = num9;
							num9 = num12 / array2[num4, j];
						}
						num13 += array3[num4, j + 1] * (float)num9;
					}
					if (array4[num4, j] > 0f && num13 > array4[num4, j])
					{
						num13 = array4[num4, j];
						num10 += num11;
						num11 = 0;
					}
					num14 += num13;
					num8 = num7;
					num7 += array[num4, j];
					if (flag2)
					{
						break;
					}
				}
				if (!(myf.bSQ5ZRXZ == "1") && (!(myf.bSQ24XSXZ == "1") || myc.ID_TYPE == 7) && myf.rifeiyongxianzhi > 0f && myf.rifeiyongxianzhi < num14)
				{
					num14 = myf.rifeiyongxianzhi;
				}
				if (myf.bSQ5ZRXZ == "1" && array4[num4, 4] > 0f && num14 > array4[num4, 4])
				{
					num14 = array4[num4, 4];
				}
				num += num14;
				num14 = 0f;
				if (myf.bSQ24XSXZ == "1" && myc.ID_TYPE != 7 && array4[num4, 4] > 0f && num > array4[num4, 4])
				{
					num = array4[num4, 4];
				}
				if (flag2)
				{
					break;
				}
				num4++;
				if (num4 > 6)
				{
					num4 = 0;
				}
			}
			if (myf.bSQ24XSXZ == "1" && myc.ID_TYPE != 7)
			{
				num += num5;
			}
			if (myf.Bxunhuanjifei == 1)
			{
				if (myf.Lxunhuanjifei < num)
				{
					num = myf.Lxunhuanjifei;
				}
				num += myf.Lxunhuanjifei * (float)num2;
			}
			if (num < 0f)
			{
				num = 0f;
			}
			return Convert.ToDecimal(num);
		}
public decimal getFee(M_Card cc1, M_FEE m_f, DateTime nows, out decimal f_YouHuiJinE, out decimal t_YouHuiShiJian, out DateTime outtInTime)
		{
			string text = "";
			string value = "";
			decimal num = default(decimal);
			decimal num2 = default(decimal);
			decimal num3 = default(decimal);
			decimal num4 = default(decimal);
			int num5 = 0;
			int num6 = 0;
			int num7 = 0;
			DateTime now = nows;
			DateTime now2 = nows;
			if (cc1 != null && cc1.DUTY == "0" && (cc1.ID_TYPE == 0 || cc1.ID_TYPE == 3 || cc1.ID_TYPE == 7) && (cc1.IO == 1 || cc1.IO == 3))
			{
				now = nows;
				if (cc1.IO == 3)
				{
					cc1.INNTIME = cc1.LASTDATE;
					m_f.FREEINNTIME = Convert.ToInt32(m_f.Tfangxing);
				}
				now2 = Convert.ToDateTime(cc1.INNTIME);
				value = cc1.INNTIME;
				num5 = Convert.ToInt32((now - now2).TotalMinutes);
				num7 = Convert.ToInt32(cc1.FREETIME) + m_f.SET_FREETIME;
				switch (m_f.ID_TYPE)
				{
				case 0:
					Console.WriteLine("时段计费");
					if (num5 <= m_f.FREEINNTIME)
					{
						num4 = default(decimal);
						num6 = 0;
					}
					else if (num7 <= num5)
					{
						num6 = num7;
						DateTime dt5 = now2.AddMinutes(num6);
						num = getFeeshiduan(cc1, m_f, dt5);
						cc1.INNTIME = now2.AddMinutes(num6).ToString();
						num4 = getFeeshiduan(cc1, m_f, now);
					}
					else
					{
						num6 = num5;
						DateTime dt6 = now2.AddMinutes(num6);
						num = getFeeshiduan(cc1, m_f, dt6);
						num4 = default(decimal);
					}
					break;
				case 1:
					Console.WriteLine("时区计费");
					if (num5 <= m_f.FREEINNTIME)
					{
						num4 = default(decimal);
						num6 = 0;
					}
					else if (num7 <= num5)
					{
						num6 = num7;
						DateTime dt3 = now2.AddMinutes(num6);
						num = getFeeshiqu(cc1, m_f, dt3);
						cc1.INNTIME = now2.AddMinutes(num6).ToString();
						num4 = getFeeshiqu(cc1, m_f, now);
					}
					else
					{
						num6 = num5;
						DateTime dt4 = now2.AddMinutes(num6);
						num = getFeeshiqu(cc1, m_f, dt4);
						num4 = default(decimal);
					}
					break;
				case 2:
					Console.WriteLine("区段计费");
					if (num5 <= m_f.FREEINNTIME)
					{
						num4 = default(decimal);
						num6 = 0;
					}
					else if (num7 <= num5)
					{
						num6 = num7;
						DateTime dt = now2.AddMinutes(num6);
						num = getFeequduan(cc1, m_f, dt);
						cc1.INNTIME = now2.AddMinutes(num6).ToString();
						num4 = getFeequduan(cc1, m_f, now);
					}
					else
					{
						num6 = num5;
						DateTime dt2 = now2.AddMinutes(num6);
						num = getFeeshiqu(cc1, m_f, dt2);
						num4 = default(decimal);
					}
					break;
				default:
					num4 = default(decimal);
					num6 = 0;
					Console.WriteLine("设置错误");
					break;
				}
				double value2 = Convert.ToDouble(cc1.FREEMONEY) * 0.01;
				decimal num8 = -Convert.ToDecimal(value2);
				if (m_f.FIXEDINCOME < 0m)
				{
					num8 = m_f.FIXEDINCOME + num8;
				}
				else if (num == 0m && num4 == 0m)
				{
					num4 = m_f.FIXEDINCOME;
				}
				num3 = num4 + num8;
				if (num8 < 0m)
				{
					if (num3 >= 0m)
					{
						num += Math.Abs(num8);
					}
					else
					{
						num += num4;
						num3 = default(decimal);
					}
				}
			}
			try
			{
				outtInTime = Convert.ToDateTime(value);
			}
			catch (Exception)
			{
				outtInTime = nows;
			}
			f_YouHuiJinE = num;
			t_YouHuiShiJian = num6;
			return num3;
		}
}}
