using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Linq;

public class SwaggerFileOperationFilter : IOperationFilter
{
	public void Apply(OpenApiOperation operation, OperationFilterContext context)
	{
		if (operation.RequestBody == null)
			return;

		foreach (var content in operation.RequestBody.Content)
		{
			if (content.Key == "multipart/form-data")
			{
				var fileParams = context.MethodInfo.GetParameters()
					.Where(p => p.ParameterType == typeof(Microsoft.AspNetCore.Http.IFormFile));

				foreach (var param in fileParams)
				{
					content.Value.Schema = new OpenApiSchema
					{
						Type = "string",
						Format = "binary"
					};
				}
			}
		}
	}
}
