using System.IO;
using Movo.Data;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Movo.Tests
{
    public class DataContractTests
    {
        // Parse without converting date strings, so we see the exact text
        private static JObject ToJson(Session session)
        {
            string json = JsonConvert.SerializeObject(session, ContractJson.Settings);
            using var reader = new JsonTextReader(new StringReader(json)) { DateParseHandling = DateParseHandling.None };
            return JObject.Load(reader);
        }

        [Test]
        public void FieldNames_AreCamelCase()
        {
            JObject json = ToJson(TestData.EndedSession());
            Assert.IsNotNull(json["sessionId"]);
            Assert.IsNull(json["SessionId"]);
            Assert.IsNotNull(json["tasks"][0]["attempts"][0]["completionTimeSec"]);
        }

        [Test]
        public void Status_IsWrittenAsUpperCaseText()
        {
            JObject json = ToJson(TestData.EndedSession());
            Assert.AreEqual("ENDED", (string)json["status"]);
        }

        [Test]
        public void MissingValues_AreNull_NotZero()
        {
            JObject json = ToJson(TestData.EndedSession());
            JToken secondAttempt = json["tasks"][0]["attempts"][1];
            Assert.AreEqual(JTokenType.Null, secondAttempt["completionTimeSec"].Type);
            Assert.AreEqual(JTokenType.Null, secondAttempt["accuracy"].Type);
            Assert.AreEqual(JTokenType.Null, json["tasks"][0]["performanceScore"].Type);
        }

        [Test]
        public void Timestamps_AreUtcIsoWithThreeMillisecondDigits()
        {
            JObject json = ToJson(TestData.EndedSession());
            Assert.AreEqual("2026-12-01T10:15:00.000Z", (string)json["startTime"]);
            Assert.AreEqual("2026-12-01T10:15:20.000Z", (string)json["endTime"]);
        }

        [Test]
        public void RoundTrip_KeepsAllValues()
        {
            Session original = TestData.EndedSession();
            string json = JsonConvert.SerializeObject(original, ContractJson.Settings);
            Session copy = JsonConvert.DeserializeObject<Session>(json, ContractJson.Settings);

            Assert.AreEqual(original.StartTime, copy.StartTime);
            Assert.AreEqual(SessionStatus.Ended, copy.Status);
            Assert.AreEqual(2, copy.Tasks[0].Attempts.Count);
            Assert.IsNull(copy.Tasks[0].Attempts[1].Accuracy);
            Assert.AreEqual(0.9f, copy.Tasks[0].Attempts[0].Accuracy.Value, 0.0001f);
        }
    }
}