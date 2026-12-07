using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CsvHelper;
using DFM.Entities;

namespace DFM.Exchange.Importer
{
	public class CSVImporter
	{
		public CSVImporter(Plan plan, String content)
		{
			if (content.Length > plan.ArchiveSize)
			{
				addError(0, ImporterError.Size);
				return;
			}

			content = content.Replace("\r", "\n");

			using TextReader reader = new StringReader(content);

			var config = new CsvReaderOptions()
			{
				MissingField = CsvMissingFieldHandling.ReturnEmpty,
			};

			using var csv = CsvReader.Create(reader, config);

			Int16 line = 0;

			while (csv.Read())
			{
				try
				{
					line++;

					readMove(csv, line);
				}
				catch (CsvFormatException exception)
				{
					addError(line, handleFieldError(csv, exception));
				}
			}

			if (line > plan.ArchiveLine)
			{
				addError(0, ImporterError.Lines);
			}

			var validHeaders =
				typeof(MoveCsv)
					.GetProperties()
					.Select(p => p.Name)
					.ToList();

			var hasNonValidHeaders =
				csv.Headers
					.Any(h => !validHeaders.Contains(h));

			if (hasNonValidHeaders)
			{
				addError(0, ImporterError.Header);
			}

			if (!MoveList.Any() && !ErrorList.Any())
			{
				addError(0, ImporterError.Empty);
			}
		}

		private void readMove(CsvReader csv, Int16 line)
		{
			var move = csv.GetRecord<MoveCsv>();

			if (move == null) return;

			var noNature = move.Nature == null;

			var noAccounts =
				String.IsNullOrEmpty(move.In)
			        && String.IsNullOrEmpty(move.Out);

			if (noNature && noAccounts)
			{
				addError(line, ImporterError.NatureRequired);
				return;
			}

			move.Position = line;
			MoveList.Add(move);
		}

		private ImporterError handleFieldError(CsvReader csv, CsvFormatException exception)
		{
			var name = csv.Headers[exception.FieldIndex];
			var value = exception.Member;

			switch (name)
			{
				case "Date":
					return value == ""
						? ImporterError.DateRequired
						: ImporterError.DateInvalid;

				case "Nature":
					return value == ""
						? ImporterError.NatureRequired
						: ImporterError.NatureInvalid;

				case "Value":
					return ImporterError.ValueInvalid;

				default:

					if (name.StartsWith("Value"))
						return value == ""
							? ImporterError.DetailValueRequired
							: ImporterError.DetailValueInvalid;

					if (name.StartsWith("Amount"))
						return value == ""
							? ImporterError.DetailAmountRequired
							: ImporterError.DetailAmountInvalid;

					if (name.StartsWith("Conversion"))
						return ImporterError.DetailConversionInvalid;

					throw exception;
			}
		}

		private void addError(Int16 line, ImporterError error)
		{
			if (!ErrorList.ContainsKey(line))
				ErrorList.Add(line, new List<ImporterError>());

			ErrorList[line].Add(error);
		}

		public IDictionary<Int16, IList<ImporterError>> ErrorList { get; }
			= new Dictionary<Int16, IList<ImporterError>>();

		public IList<MoveCsv> MoveList { get; }
			= new List<MoveCsv>();
	}
}
