using System.IO;
using Movo.Data;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Movo.Tests
{
    public class FirestoreMapperTests
    {
        private const string Root = "projects/test-project/databases/(default)/documents";

        private static JArray Writes()
        {
            string body = FirestoreMapper.BuildCommitBody(TestData.EndedSession(), "test-project");
            using var reader = new JsonTextReader(new StringReader(body)) { DateParseHandling = DateParseHandling.None };
            return (JArray)JObject.Load(reader)["writes"];
        }

        private static JToken Fields(JArray writes, int index) => writes[index]["update"]["fields"];

        [Test]
        public void OneWritePerDocument()
        {
            // 1 session + 1 task + 2 attempts
            Assert.AreEqual(4, Writes().Count);
        }

        [Test]
        public void DocumentNames_UseOurIds_InThreeCollections()
        {
            JArray w = Writes();
            Assert.AreEqual($"{Root}/sessions/s-1", (string)w[0]["update"]["name"]);
            Assert.AreEqual($"{Root}/tasks/t-1", (string)w[1]["update"]["name"]);
            Assert.AreEqual($"{Root}/attempts/a-1", (string)w[2]["update"]["name"]);
            Assert.AreEqual($"{Root}/attempts/a-2", (string)w[3]["update"]["name"]);
        }

        [Test]
        public void ParentDocuments_DoNotContainChildLists()
        {
            JArray w = Writes();
            Assert.IsNull(Fields(w, 0)["tasks"]);
            Assert.IsNull(Fields(w, 1)["attempts"]);
        }

        [Test]
        public void ChildDocuments_KeepTheirParentId()
        {
            JArray w = Writes();
            Assert.AreEqual("s-1", (string)Fields(w, 1)["sessionId"]["stringValue"]);
            Assert.AreEqual("t-1", (string)Fields(w, 2)["taskId"]["stringValue"]);
        }

        [Test]
        public void Values_UseFirestoreTypes()
        {
            JArray w = Writes();
            JToken session = Fields(w, 0);
            JToken task = Fields(w, 1);
            JToken attempt1 = Fields(w, 2);
            JToken attempt2 = Fields(w, 3);

            Assert.AreEqual("2026-12-01T10:15:00.000Z", (string)session["startTime"]["timestampValue"]);
            Assert.AreEqual("ENDED", (string)session["status"]["stringValue"]);
            Assert.AreEqual("1", (string)task["levelNumber"]["integerValue"]);
            Assert.AreEqual(true, (bool)attempt1["completed"]["booleanValue"]);
            Assert.AreEqual(0.9, (double)attempt1["accuracy"]["doubleValue"], 1e-9);
            Assert.AreEqual(JTokenType.Null, attempt2["accuracy"]["nullValue"].Type);
        }
    }
}