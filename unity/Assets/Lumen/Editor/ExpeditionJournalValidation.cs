#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using Lumen.Core;
using Lumen.Runtime;
using Lumen.World;
using UnityEditor;
using UnityEngine;

namespace Lumen.Editor
{
    public static class ExpeditionJournalValidation
    {
        [MenuItem("Numerion/Validate Expedition Field Guide")]
        public static void Run()
        {
            int checks=0;
            void Require(bool condition,string message)
            { checks++;if(!condition)throw new InvalidOperationException("Expedition journal: "+message); }
            var catalog=ContentCatalog.CreateDefault();var service=new StudyTestService(catalog);
            for(int grade=7;grade<=9;grade++)for(int island=0;island<3;island++)
            {
                var save=new GameSave();save.Profile.Grade=grade;ProfileRules.Normalize(save.Profile);
                var profile=save.Profile;var journal=save.Purchases;
                Require(!ExpeditionFieldGuide.RecordTextbook(journal,grade,island),"Textbook alone cannot replace the island visit.");
                Require(!ExpeditionFieldGuide.CanClaim(profile,journal,island),"No unearned claim.");
                Require(ExpeditionFieldGuide.RecordVisit(journal,grade,island),"Actual visit accepted.");
                Require(!ExpeditionFieldGuide.RecordVisit(journal,grade,island),"Repeated visits do not grow the journal.");
                Require(ExpeditionFieldGuide.RecordTextbook(journal,grade,island),"Post-visit textbook opening recorded.");
                Require(!ExpeditionFieldGuide.RecordTextbook(journal,grade,island),"Repeated textbook opening is idempotent.");
                Require(ExpeditionFieldGuide.Steps(profile,journal,island)==2,"Two exploration steps need learning proof.");
                var failed=service.CreateTest(profile,ExpeditionFieldGuide.Topic(island),grade*17+island,6);
                while(!failed.Completed){var q=service.CurrentQuestion(failed);service.Submit(failed,q.Id,(q.CorrectOption+1)%4);}
                Require(!service.ClaimReward(profile,failed).Claimed&&!ExpeditionFieldGuide.CanClaim(profile,journal,island),"Failed test grants neither topic nor expedition reward.");
                var shortTest=service.CreateTest(profile,ExpeditionFieldGuide.Topic(island),31,1);
                var shortQ=service.CurrentQuestion(shortTest);service.Submit(shortTest,shortQ.Id,shortQ.CorrectOption);
                Require(!service.ClaimReward(profile,shortTest).Claimed&&!ExpeditionFieldGuide.CanClaim(profile,journal,island),"One question cannot satisfy the full-test requirement.");
                var passed=service.CreateTest(profile,ExpeditionFieldGuide.Topic(island),grade*31+island,6);
                while(!passed.Completed){var q=service.CurrentQuestion(passed);service.Submit(passed,q.Id,q.CorrectOption);}
                Require(service.ClaimReward(profile,passed).Claimed,"Actual complete test creates durable pass receipt.");
                Require(ExpeditionFieldGuide.Steps(profile,journal,island)==3&&ExpeditionFieldGuide.CanClaim(profile,journal,island),"All three actions unlock the claim.");
                int before=journal.Count;journal.Add(ExpeditionFieldGuide.RewardKey(grade,island));
                Require(!ExpeditionFieldGuide.CanClaim(profile,journal,island)&&journal.Count==before+1,"Claim receipt locks the once-only reward.");
                var restored=SaveNormalization.NormalizeSaveJson(SaveNormalization.ToJson(save));
                Require(ExpeditionFieldGuide.Claimed(restored.Purchases,grade,island)&&!ExpeditionFieldGuide.CanClaim(restored.Profile,restored.Purchases,island),"Real Unity JSON reload cannot reopen the reward.");
                Require(ExpeditionFieldGuide.Steps(restored.Profile,restored.Purchases,(island+1)%3)==0,"Another island is independent.");
                restored.Profile.Grade=grade==9?7:grade+1;
                Require(ExpeditionFieldGuide.Steps(restored.Profile,restored.Purchases,island)==0,"Another grade is independent.");
            }
            var legacy=SaveNormalization.NormalizeSaveJson("{\"Profile\":{\"Grade\":7},\"Purchases\":[\"first-course\"]}");
            Require(legacy.Purchases.Contains("first-course")&&!ExpeditionFieldGuide.Visited(legacy.Purchases,7,0),"Old saves and unrelated receipts remain intact.");
            foreach(int bad in new[]{int.MinValue,-1,3,int.MaxValue})
                Require(!ExpeditionFieldGuide.RecordVisit(new List<string>(),7,bad),"Invalid island rejected.");
            Require(!ExpeditionFieldGuide.RecordVisit(new List<string>(),6,0)&&!ExpeditionFieldGuide.RecordVisit(null,7,0),"Invalid grade and null journal rejected.");
            var host=new GameObject("Inactive expedition arrival probe");host.SetActive(false);
            const BindingFlags fields=BindingFlags.Instance|BindingFlags.NonPublic;
            var saveField=typeof(LumenGame).GetField("<Save>k__BackingField",fields);
            try
            {
                var runtime=host.AddComponent<LumenGame>();var save=new GameSave();save.Profile.Grade=7;
                saveField.SetValue(runtime,save);
                var actor=new GameObject("Actual expedition actor");actor.transform.SetParent(host.transform,false);
                actor.transform.position=AcademyWorld.ExpeditionCenters[0];
                typeof(LumenGame).GetField("offline",fields).SetValue(runtime,actor);
                var record=typeof(LumenGame).GetMethod("RecordExpeditionTextbookProgress",fields);
                Require((bool)record.Invoke(runtime,new object[]{LessonCatalog.GetLessons(7,Subject.Mathematics)[0]}),"Immediate textbook opening before observer tick records actual arrival.");
                Require(ExpeditionFieldGuide.Visited(save.Purchases,7,0)&&ExpeditionFieldGuide.OpenedTextbook(save.Purchases,7,0),"Visit and textbook progress arrive together without persistence side effects.");
                Require(!(bool)record.Invoke(runtime,new object[]{LessonCatalog.GetLessons(7,Subject.Mathematics)[0]}),"Repeated runtime lesson opening remains idempotent.");
                save.Profile.Grade=8;
                Require((bool)record.Invoke(runtime,new object[]{LessonCatalog.GetLessons(8,Subject.Mathematics)[0]})&&ExpeditionFieldGuide.OpenedTextbook(save.Purchases,8,0),"Changing grade while already on an island records the new grade correctly.");
                actor.transform.position=Vector3.zero;save.Profile.Grade=9;
                Require(!(bool)record.Invoke(runtime,new object[]{LessonCatalog.GetLessons(9,Subject.Mathematics)[0]}),"Opening a book in the hub does not invent an island visit.");
            }
            finally
            {
                var runtime=host.GetComponent<LumenGame>();if(runtime)saveField.SetValue(runtime,null);
                UnityEngine.Object.DestroyImmediate(host);
            }
            Debug.Log("NUMERION_EXPEDITION_JOURNAL_PASS: "+checks+" checks / 9 grade-island combinations / actual six-question tests and JsonUtility reload.");
        }
    }
}
#endif
