MyCloudFunctionMicroservice
---------------------------

MyCloudFunctionMicroservice is an ASP.NET Core Minimal API microservice built on .NET 8. It leverages the OpenAI Chat API (via the OpenAI.Chat library) to provide advanced text processing features such as translation, summarization, categorization, grammar correction, and entity recognition. The service is stateless and optimized for serverless deployments (e.g., Google Cloud Functions or Google Cloud Run).

Features:
- Translation: Detects the language of the input text and translates it to a specified target language.
- Summarization: Generates a concise summary of the input text.
- Categorization:
  - Evaluates provided categories (returns up to 3 if provided; if fewer are supplied, returns them all).
  - Additionally suggests 3 new categories with percentage relevance.
- Grammar Correction: Corrects spelling and grammar mistakes in the input text.
- Entity Recognition: Extracts specific entities (such as dates, passport numbers, expiration dates, document numbers, etc.) from the input text.

Project Structure:
---------------------------------
MyCloudFunctionMicroservice/
  Models/
    TranslateRequest.cs
    SummarizeRequest.cs
    CategorizeRequest.cs
    GrammarRequest.cs
    EntitiesRequest.cs
  Services/
    OpenAiChatService.cs
  Program.cs
  README.md
  MyCloudFunctionMicroservice.csproj

- Models: Contains the request model classes/records for each endpoint.
- Services: Contains the service class that wraps the OpenAI.Chat library calls.
- Program.cs: Contains the minimal API endpoint definitions and application configuration.

Setup and Installation:
---------------------------------
1. Clone the repository:
   git clone https://github.com/yourusername/MyCloudFunctionMicroservice.git
   cd MyCloudFunctionMicroservice

2. Install the required NuGet packages:
   Ensure you have the .NET 8 SDK installed.
   In the project directory, run:
   
       dotnet add package OpenAI.Chat

   (Add any additional packages if necessary.)

3. Configure Environment Variables:
   The application requires an OpenAI API key. For local development, set the OPENAI_API_KEY either in the launchSettings.json (located in the Properties folder) or as an environment variable.
   Example launchSettings.json snippet:
   
       {
         "$schema": "http://json.schemastore.org/launchsettings.json",
         "profiles": {
           "http": {
             "commandName": "Project",
             "dotnetRunMessages": true,
             "launchBrowser": true,
             "launchUrl": "swagger",
             "applicationUrl": "http://localhost:5162",
             "environmentVariables": {
               "ASPNETCORE_ENVIRONMENT": "Development",
               "OPENAI_API_KEY": "your-real-api-key-here"
             }
           }
         }
       }
   and in Program.cs:
   
       builder.Configuration["OPENAI_API_KEY"] = "Replace with your actual API key"; // Replace with your actual API key   

5. Build the Project:
   
       dotnet build

6. Run the Application:
   
       dotnet run

   The API will start (for example, at http://localhost:5162). If Swagger is enabled, you can test the endpoints via the Swagger UI.

Endpoints:
---------------------------------
- POST /translate
  Accepts a JSON payload with the text and target language to perform translation.

- POST /summarize
  Accepts a JSON payload with the text and returns a concise summary.

- POST /categorize
  Accepts a JSON payload with the text and an array of provided categories.
  The endpoint evaluates the provided categories (returning up to 3) and additionally suggests 3 new categories.
  Example JSON request:
      {
          "Text": "The new smartphone features innovative design and excellent battery life.",
          "Categories": ["Technology", "Lifestyle", "Business"]
      }

- POST /grammar-correct
  Accepts a JSON payload with text containing grammatical or spelling mistakes and returns a corrected version.

- POST /entities
  Accepts a JSON payload with the text and extracts specific entities such as dates and document numbers (e.g., passport numbers, expiration dates).

Testing:
---------------------------------
You can test the endpoints using tools like curl, Postman, or the Swagger UI.

Example: Testing the Summarization Endpoint with curl
   curl -X POST "http://localhost:5162/summarize" -H "Content-Type: application/json" -d "{\"Text\": \"[your long text here]\"}"

Example: Testing the Grammar Correction Endpoint with curl
   curl -X POST "http://localhost:5162/grammar-correct" -H "Content-Type: application/json" -d "{\"Text\": \"i has a apple and i dont know how to use it properly.\"}"

Deployment:
---------------------------------
This microservice is stateless and can be deployed as:
- A cloud function (e.g., on Google Cloud Functions)
- A containerized service (e.g., on Google Cloud Run)

This README should provide your collaborators with all the necessary information to understand, set up, test, and contribute to the project.
