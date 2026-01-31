namespace SuperMarketPOS.Api.Extensions
{
    public static class ApplicationBuilderExtensions
    {
        public static WebApplication UseCorsPolicy(this WebApplication app)
        {
            app.UseCors("FrontendCors");
            return app;
        }

        public static WebApplication UseSuperMarketPOSSwagger(this WebApplication app)
        {
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI(c =>
                {
                    c.SwaggerEndpoint("/swagger/v1/swagger.json", "SuperMarketPOS API v1");
                    c.RoutePrefix = "swagger";
                });
            }
            return app;
        }
    }
}
