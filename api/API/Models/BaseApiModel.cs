using System.Runtime.CompilerServices;
using DFM.BaseWeb.Models;

[assembly: InternalsVisibleTo("DFM.Api.Tests")]
namespace DFM.API.Models
{
	public class BaseApiModel : BaseModel
	{
		public BaseApiModel()
		{
			Environment = new Environment(
				theme,
				language,
				tfaForgottenWarning
			);
		}

		internal Environment Environment { get; }
	}
}
